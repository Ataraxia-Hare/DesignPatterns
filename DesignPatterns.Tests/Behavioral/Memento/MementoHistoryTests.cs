using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for snapshot history ordering, branch replacement, failure recovery and callback reentrancy.
/// </summary>
public class MementoHistoryTests
{
    /// <summary>
    /// Verifies that a missing originator is rejected with the offending parameter name.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenOriginatorIsNull()
    {
        Assert.Throws<ArgumentNullException>("originator", () => new MementoHistory(null!));
    }

    /// <summary>
    /// Verifies that constructing a history does not capture or restore state.
    /// </summary>
    [Fact]
    public void Constructor_CreatesEmptyHistory_WithoutCallingOriginator()
    {
        var originator = new CallbackOriginator { Value = 42 };
        var history = new MementoHistory(originator);

        AssertState(history, 0, 0);
        Assert.Equal(42, originator.Value);
        Assert.Equal(0, originator.CaptureCalls);
        Assert.Empty(originator.Restored);
    }

    /// <summary>
    /// Verifies that saving records every checkpoint without changing the state or interpreting duplicate snapshots.
    /// </summary>
    [Fact]
    public void Save_RecordsCurrentState_WithoutRestoringOrDeduplicating()
    {
        var originator = new CallbackOriginator { Value = 42 };
        var history = new MementoHistory(originator);

        history.Save();
        history.Save();

        AssertState(history, 2, 0);
        Assert.Equal(42, originator.Value);
        Assert.Equal(2, originator.CaptureCalls);
        Assert.Empty(originator.Restored);
        history.Undo();
        history.Undo();
        Assert.Equal(42, originator.Value);
        AssertState(history, 0, 2);
    }

    /// <summary>
    /// Verifies that undo and redo restore the exact opaque tokens in last-in, first-out order.
    /// </summary>
    [Fact]
    public void UndoAndRedo_RestoreSavedTokens_InLastInFirstOutOrder()
    {
        var originator = new CallbackOriginator();
        var history = new MementoHistory(originator);
        for (var value = 1; value <= 3; value++)
        {
            history.Save();
            originator.Value = value;
        }

        var checkpoints = originator.Created.ToArray();
        AssertState(history, 3, 0);
        for (var value = 2; value >= 0; value--)
        {
            history.Undo();
            Assert.Equal(value, originator.Value);
            Assert.Same(checkpoints[value], originator.Restored[^1]);
            AssertState(history, value, 3 - value);
        }

        var redoTokens = originator.Created.Skip(3).ToArray();
        for (var value = 1; value <= 3; value++)
        {
            history.Redo();
            Assert.Equal(value, originator.Value);
            Assert.Same(redoTokens[3 - value], originator.Restored[^1]);
            AssertState(history, value, 3 - value);
        }
    }

    /// <summary>
    /// Verifies that the state at undo or redo time is captured, including edits made outside the history.
    /// </summary>
    [Fact]
    public void UndoAndRedo_CaptureLiveState_AndSupportRepeatedCycles()
    {
        var originator = new CallbackOriginator();
        var history = new MementoHistory(originator);
        history.Save();
        originator.Value = 1;
        history.Undo();
        originator.Value = 2;
        history.Redo();
        Assert.Equal(1, originator.Value);

        for (var cycle = 0; cycle < 3; cycle++)
        {
            history.Undo();
            Assert.Equal(2, originator.Value);
            AssertState(history, 0, 1);
            history.Redo();
            Assert.Equal(1, originator.Value);
            AssertState(history, 1, 0);
        }
    }

    /// <summary>
    /// Verifies that saving a new edit discards all redo entries while preserving earlier undo checkpoints.
    /// </summary>
    [Fact]
    public void Save_DiscardsRedoBranch_AfterSuccessfulCapture()
    {
        var originator = new CallbackOriginator();
        var history = new MementoHistory(originator);
        for (var value = 1; value <= 3; value++)
        {
            history.Save();
            originator.Value = value;
        }

        history.Undo();
        history.Undo();
        history.Save();
        Assert.Equal(1, originator.Value);
        AssertState(history, 2, 0);
        originator.Value = 10;

        Assert.Throws<InvalidOperationException>(history.Redo);
        history.Undo();
        Assert.Equal(1, originator.Value);
        history.Undo();
        Assert.Equal(0, originator.Value);
    }

    /// <summary>
    /// Verifies that unavailable operations throw without calling the originator or damaging the opposite stack.
    /// </summary>
    /// <param name="operation">The unavailable operation.</param>
    [Theory]
    [InlineData("Undo")]
    [InlineData("Redo")]
    public void EmptyOperation_Throws_WithoutCallingOriginator(string operation)
    {
        var originator = new CallbackOriginator();
        var history = new MementoHistory(originator);
        Assert.Throws<InvalidOperationException>(() => ChangeHistory(history, operation));
        Assert.Equal(0, originator.CaptureCalls);
        Assert.Empty(originator.Restored);
        history.Save();
        originator.Value = 1;
        if (operation == "Undo")
        {
            history.Undo();
        }

        var captures = originator.CaptureCalls;
        var restores = originator.Restored.Count;

        Assert.Throws<InvalidOperationException>(() => ChangeHistory(history, operation));

        Assert.Equal(captures, originator.CaptureCalls);
        Assert.Equal(restores, originator.Restored.Count);
        AssertState(history, operation == "Undo" ? 0 : 1, operation == "Undo" ? 1 : 0);
        ChangeHistory(history, operation == "Undo" ? "Redo" : "Undo");
        Assert.Equal(operation == "Undo" ? 1 : 0, originator.Value);
    }

    /// <summary>
    /// Verifies that capture failures and invalid null results preserve both branches and allow retries.
    /// </summary>
    /// <param name="operation">The operation whose capture fails.</param>
    /// <param name="returnNull">Whether capture violates the contract by returning null instead of throwing.</param>
    [Theory]
    [InlineData("Save", false)]
    [InlineData("Undo", false)]
    [InlineData("Redo", false)]
    [InlineData("Save", true)]
    [InlineData("Undo", true)]
    [InlineData("Redo", true)]
    public void FailedCapture_PreservesHistory_AndAllowsRetry(string operation, bool returnNull)
    {
        var (originator, history) = CreateBranchedHistory();
        var expected = new InvalidOperationException("Capture failed.");
        originator.CaptureAction = returnNull ? null : () => throw expected;
        originator.ReturnNull = returnNull;
        var restores = originator.Restored.Count;

        var actual = Assert.Throws<InvalidOperationException>(() => ChangeHistory(history, operation));

        if (!returnNull)
        {
            Assert.Same(expected, actual);
        }

        AssertState(history, 2, 1);
        Assert.Equal(2, originator.Value);
        Assert.Equal(restores, originator.Restored.Count);
        originator.CaptureAction = null;
        originator.ReturnNull = false;
        ChangeHistory(history, operation);
        AssertState(history, operation == "Undo" ? 1 : 3, operation == "Undo" ? 2 : 0);
        Assert.Equal(operation switch { "Undo" => 1, "Redo" => 3, _ => 2 }, originator.Value);
        VerifyRemainingHistory(originator, history, operation);
    }

    /// <summary>
    /// Verifies that restoration failures preserve history, propagate unchanged and retry the same target token.
    /// </summary>
    /// <param name="operation">The restoration operation that fails.</param>
    [Theory]
    [InlineData("Undo")]
    [InlineData("Redo")]
    public void FailedRestore_PreservesHistory_AndRetriesSameMemento(string operation)
    {
        var (originator, history) = CreateBranchedHistory();
        var expected = new InvalidOperationException("Restore failed.");
        IMemento? attempted = null;
        originator.RestoreAction = memento =>
        {
            attempted = memento;
            throw expected;
        };

        var actual = Assert.Throws<InvalidOperationException>(() => ChangeHistory(history, operation));

        Assert.Same(expected, actual);
        Assert.NotNull(attempted);
        AssertState(history, 2, 1);
        Assert.Equal(2, originator.Value);
        originator.RestoreAction = null;
        ChangeHistory(history, operation);
        Assert.Same(attempted, originator.Restored[^1]);
        AssertState(history, operation == "Undo" ? 1 : 3, operation == "Undo" ? 2 : 0);
        VerifyRemainingHistory(originator, history, operation);
    }

    /// <summary>
    /// Verifies that callback reads observe history before the active operation is committed.
    /// </summary>
    /// <param name="operation">The operation whose callbacks observe history.</param>
    [Theory]
    [InlineData("Save")]
    [InlineData("Undo")]
    [InlineData("Redo")]
    public void Properties_DescribePreOperationHistory_DuringCallbacks(string operation)
    {
        var (originator, history) = CreateBranchedHistory();
        var observations = new List<(int Undo, int Redo, bool CanUndo, bool CanRedo)>();

        void Observe()
        {
            observations.Add((history.UndoCount, history.RedoCount, history.CanUndo, history.CanRedo));
        }

        originator.CaptureAction = Observe;
        originator.RestoreAction = _ => Observe();

        ChangeHistory(history, operation);

        Assert.Equal(operation == "Save" ? 1 : 2, observations.Count);
        Assert.All(observations, state => Assert.Equal((2, 1, true, true), state));
    }

    /// <summary>
    /// Verifies that every mutating member rejects reentry during capture and restoration and releases its guard.
    /// </summary>
    /// <param name="operation">The outer history operation.</param>
    /// <param name="duringRestore">Whether reentry occurs during restoration rather than capture.</param>
    /// <param name="nestedOperation">The mutating operation attempted from the callback.</param>
    [Theory]
    [InlineData("Save", false, "Save")]
    [InlineData("Save", false, "Undo")]
    [InlineData("Save", false, "Redo")]
    [InlineData("Save", false, "Clear")]
    [InlineData("Undo", false, "Save")]
    [InlineData("Undo", false, "Undo")]
    [InlineData("Undo", false, "Redo")]
    [InlineData("Undo", false, "Clear")]
    [InlineData("Redo", false, "Save")]
    [InlineData("Redo", false, "Undo")]
    [InlineData("Redo", false, "Redo")]
    [InlineData("Redo", false, "Clear")]
    [InlineData("Undo", true, "Save")]
    [InlineData("Undo", true, "Undo")]
    [InlineData("Undo", true, "Redo")]
    [InlineData("Undo", true, "Clear")]
    [InlineData("Redo", true, "Save")]
    [InlineData("Redo", true, "Undo")]
    [InlineData("Redo", true, "Redo")]
    [InlineData("Redo", true, "Clear")]
    public void MutatingCallbacks_RejectReentry_AndAllowRetry(
        string operation, bool duringRestore, string nestedOperation)
    {
        var (originator, history) = CreateBranchedHistory();

        void Reenter()
        {
            ChangeHistory(history, nestedOperation);
        }

        if (duringRestore)
        {
            originator.RestoreAction = _ => Reenter();
        }
        else
        {
            originator.CaptureAction = Reenter;
        }

        Assert.Throws<InvalidOperationException>(() => ChangeHistory(history, operation));

        AssertState(history, 2, 1);
        Assert.Equal(2, originator.Value);
        originator.CaptureAction = null;
        originator.RestoreAction = null;
        ChangeHistory(history, operation);
        AssertState(history, operation == "Undo" ? 1 : 3, operation == "Undo" ? 2 : 0);
        VerifyRemainingHistory(originator, history, operation);
    }

    /// <summary>
    /// Verifies that clearing both branches is repeatable and does not invoke the originator or change its state.
    /// </summary>
    [Fact]
    public void Clear_ForgetsBothBranches_WithoutCallingOriginator_AndAllowsReuse()
    {
        var (originator, history) = CreateBranchedHistory();
        originator.CaptureAction = () => throw new InvalidOperationException("Capture must not run.");
        originator.RestoreAction = _ => throw new InvalidOperationException("Restore must not run.");

        history.Clear();
        history.Clear();

        AssertState(history, 0, 0);
        Assert.Equal(2, originator.Value);
        originator.CaptureAction = null;
        originator.RestoreAction = null;
        history.Save();
        originator.Value = 10;
        history.Undo();
        Assert.Equal(2, originator.Value);
        history.Redo();
        Assert.Equal(10, originator.Value);
    }

    /// <summary>
    /// Verifies that the caretaker integrates with the reusable originator base class rather than requiring custom tokens.
    /// </summary>
    [Fact]
    public void History_WorksWithOriginatorBaseClass()
    {
        var originator = new StringOriginator { Text = "before" };
        var history = new MementoHistory(originator);

        history.Save();
        originator.Text = "after";
        history.Undo();
        Assert.Equal("before", originator.Text);
        history.Redo();
        Assert.Equal("after", originator.Text);
    }

    private static (CallbackOriginator Originator, MementoHistory History) CreateBranchedHistory()
    {
        var originator = new CallbackOriginator();
        var history = new MementoHistory(originator);
        for (var value = 1; value <= 3; value++)
        {
            history.Save();
            originator.Value = value;
        }

        history.Undo();
        return (originator, history);
    }

    private static void VerifyRemainingHistory(CallbackOriginator originator, MementoHistory history, string operation)
    {
        if (operation == "Undo")
        {
            history.Redo();
            Assert.Equal(2, originator.Value);
            history.Redo();
            Assert.Equal(3, originator.Value);
        }

        foreach (var value in new[] { 2, 1, 0 })
        {
            history.Undo();
            Assert.Equal(value, originator.Value);
        }
    }

    private static void ChangeHistory(MementoHistory history, string operation)
    {
        switch (operation)
        {
            case "Save":
                history.Save();
                break;
            case "Undo":
                history.Undo();
                break;
            case "Redo":
                history.Redo();
                break;
            case "Clear":
                history.Clear();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(operation));
        }
    }

    private static void AssertState(MementoHistory history, int undo, int redo)
    {
        Assert.Equal(undo, history.UndoCount);
        Assert.Equal(redo, history.RedoCount);
        Assert.Equal(undo > 0, history.CanUndo);
        Assert.Equal(redo > 0, history.CanRedo);
    }

    private sealed class CallbackOriginator : IOriginator
    {
        public int Value { get; set; }

        public int CaptureCalls { get; private set; }

        public List<IMemento> Created { get; } = new();

        public List<IMemento> Restored { get; } = new();

        public Action? CaptureAction { get; set; }

        public Action<IMemento>? RestoreAction { get; set; }

        public bool ReturnNull { get; set; }

        public IMemento CreateMemento()
        {
            CaptureCalls++;
            CaptureAction?.Invoke();
            if (ReturnNull)
            {
                return null!;
            }

            var memento = new ValueMemento(Value);
            Created.Add(memento);
            return memento;
        }

        public void Restore(IMemento memento)
        {
            RestoreAction?.Invoke(memento);
            Value = ((ValueMemento)memento).Value;
            Restored.Add(memento);
        }
    }

    private sealed class ValueMemento : IMemento
    {
        public ValueMemento(int value)
        {
            Value = value;
        }

        public int Value { get; }
    }

    private sealed class StringOriginator : Originator<string>
    {
        public string Text { get; set; } = string.Empty;

        protected override string CaptureState()
        {
            return Text;
        }

        protected override void RestoreState(string state)
        {
            Text = state;
        }
    }
}
