using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for opaque snapshots, originator ownership and capture and restoration hooks.
/// </summary>
public class OriginatorTests
{
    /// <summary>
    /// Verifies that constructing an originator does not invoke its capture or restore hooks.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotCaptureOrRestoreState()
    {
        var originator = new TestOriginator<int>(42);

        Assert.Equal(42, originator.State);
        Assert.Equal(0, originator.CaptureCalls);
        Assert.Equal(0, originator.RestoreCalls);
    }

    /// <summary>
    /// Verifies that the interface captures and restores all state without exposing it through the memento contract.
    /// </summary>
    [Fact]
    public void IOriginator_CapturesWithoutChangingState_AndRestoresCompleteState()
    {
        var editor = new TestOriginator<(string Text, int Cursor)>(("Hello", 5));
        IOriginator originator = editor;

        var memento = originator.CreateMemento();

        Assert.Equal(("Hello", 5), editor.State);
        Assert.Equal(1, editor.CaptureCalls);
        Assert.Equal(0, editor.RestoreCalls);

        editor.State = ("Changed", 2);
        originator.Restore(memento);

        Assert.Equal(("Hello", 5), editor.State);
        Assert.Equal(1, editor.RestoreCalls);
    }

    /// <summary>
    /// Verifies that each capture produces an independent token and snapshots can be restored in any order repeatedly.
    /// </summary>
    [Fact]
    public void CreateMemento_ReturnsDistinctReusableSnapshots()
    {
        var originator = new TestOriginator<string>("first");
        var first = originator.CreateMemento();
        var duplicate = originator.CreateMemento();
        originator.State = "second";
        var second = originator.CreateMemento();
        Assert.NotSame(first, duplicate);
        Assert.NotSame(first, second);

        originator.Restore(first);
        Assert.Equal("first", originator.State);
        originator.Restore(second);
        Assert.Equal("second", originator.State);
        originator.Restore(duplicate);
        Assert.Equal("first", originator.State);
        originator.State = "edited after restore";
        originator.Restore(first);
        Assert.Equal("first", originator.State);
    }

    /// <summary>
    /// Verifies that a derived originator can copy mutable data on capture and on every restoration.
    /// </summary>
    [Fact]
    public void MutableState_RemainsIndependent_AfterCaptureAndRepeatedRestoration()
    {
        var originator = new ListOriginator();
        originator.Items.Add("saved");
        var originalList = originator.Items;
        var memento = originator.CreateMemento();

        originalList.Add("after capture");
        originator.Restore(memento);

        Assert.Equal(new[] { "saved" }, originator.Items);
        Assert.NotSame(originalList, originator.Items);
        var restoredList = originator.Items;
        restoredList.Add("after restore");
        originator.Restore(memento);

        Assert.Equal(new[] { "saved" }, originator.Items);
        Assert.NotSame(restoredList, originator.Items);
        originalList.Clear();
        restoredList.Clear();
        Assert.Equal(new[] { "saved" }, originator.Items);
    }

    /// <summary>
    /// Verifies that a null memento is rejected before the restore hook is invoked.
    /// </summary>
    [Fact]
    public void Restore_ThrowsArgumentNullException_WhenMementoIsNull()
    {
        var originator = new TestOriginator<int>(42);

        Assert.Throws<ArgumentNullException>("memento", () => originator.Restore(null!));

        Assert.Equal(42, originator.State);
        Assert.Equal(0, originator.RestoreCalls);
    }

    /// <summary>
    /// Verifies that foreign and custom mementos are rejected without changing either originator.
    /// </summary>
    [Fact]
    public void Restore_RejectsForeignAndCustomMementos_BeforeInvokingHook()
    {
        var originator = new TestOriginator<int>(42);
        var other = new TestOriginator<int>(7);
        IMemento[] invalidMementos =
        [
            other.CreateMemento(),
            new TestOriginator<string>("different state type").CreateMemento(),
            new CustomMemento()
        ];

        foreach (var memento in invalidMementos)
        {
            Assert.Throws<ArgumentException>("memento", () => originator.Restore(memento));
        }

        Assert.Equal(42, originator.State);
        Assert.Equal(7, other.State);
        Assert.Equal(0, originator.RestoreCalls);
        Assert.Equal(0, other.RestoreCalls);
        var ownMemento = originator.CreateMemento();
        originator.State = 100;
        originator.Restore(ownMemento);
        Assert.Equal(42, originator.State);
    }

    /// <summary>
    /// Verifies that nullable captured values are valid states rather than missing mementos.
    /// </summary>
    [Fact]
    public void CreateMemento_SupportsNullState()
    {
        var originator = new TestOriginator<string?>(null);

        var memento = originator.CreateMemento();
        originator.State = "changed";
        originator.Restore(memento);

        Assert.NotNull(memento);
        Assert.Null(originator.State);
    }

    /// <summary>
    /// Verifies that capture exceptions propagate unchanged and do not invalidate existing snapshots.
    /// </summary>
    [Fact]
    public void CreateMemento_PropagatesHookException_AndAllowsRetry()
    {
        var originator = new TestOriginator<int>(42);
        var existing = originator.CreateMemento();
        var expected = new InvalidOperationException("Capture failed.");
        originator.CaptureAction = () => throw expected;

        var actual = Assert.Throws<InvalidOperationException>(() => originator.CreateMemento());

        Assert.Same(expected, actual);
        Assert.Equal(42, originator.State);
        originator.CaptureAction = null;
        originator.State = 7;
        var retried = originator.CreateMemento();
        originator.Restore(existing);
        Assert.Equal(42, originator.State);
        originator.Restore(retried);
        Assert.Equal(7, originator.State);
    }

    /// <summary>
    /// Verifies that restore exceptions propagate unchanged and leave a well-behaved snapshot available for retry.
    /// </summary>
    [Fact]
    public void Restore_PropagatesHookException_AndAllowsRetry()
    {
        var originator = new TestOriginator<int>(42);
        var memento = originator.CreateMemento();
        originator.State = 7;
        var expected = new InvalidOperationException("Restore failed.");
        originator.RestoreAction = () => throw expected;

        var actual = Assert.Throws<InvalidOperationException>(() => originator.Restore(memento));

        Assert.Same(expected, actual);
        Assert.Equal(7, originator.State);
        originator.RestoreAction = null;
        originator.Restore(memento);
        Assert.Equal(42, originator.State);
    }

    private sealed class TestOriginator<T> : Originator<T>
    {
        public TestOriginator(T state)
        {
            State = state;
        }

        public T State { get; set; }

        public int CaptureCalls { get; private set; }

        public int RestoreCalls { get; private set; }

        public Action? CaptureAction { get; set; }

        public Action? RestoreAction { get; set; }

        protected override T CaptureState()
        {
            CaptureCalls++;
            CaptureAction?.Invoke();
            return State;
        }

        protected override void RestoreState(T state)
        {
            RestoreCalls++;
            RestoreAction?.Invoke();
            State = state;
        }
    }

    private sealed class ListOriginator : Originator<List<string>>
    {
        public List<string> Items { get; private set; } = [];

        protected override List<string> CaptureState()
        {
            return [.. Items];
        }

        protected override void RestoreState(List<string> state)
        {
            Items = [.. state];
        }
    }

    private sealed class CustomMemento : IMemento
    {
    }
}
