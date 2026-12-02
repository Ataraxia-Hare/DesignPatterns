using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for colleague binding and communication through a mediator without direct peer references.
/// </summary>
public class ColleagueTests
{
    /// <summary>
    /// Verifies that a colleague requires a mediator.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenMediatorIsNull()
    {
        Assert.Throws<ArgumentNullException>("mediator", () => new ValueColleague(null!));
    }

    /// <summary>
    /// Verifies that binding a colleague does not report an event during construction.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotNotifyMediator()
    {
        var mediator = new CallbackMediator();

        _ = new ValueColleague(mediator);

        Assert.Empty(mediator.Calls);
    }

    /// <summary>
    /// Verifies that the protected mediator property retains the original interface implementation.
    /// </summary>
    [Fact]
    public void Mediator_ReturnsOriginalInstance_ForTheWholeLifetime()
    {
        var mediator = new CallbackMediator();
        var colleague = new ValueColleague(mediator);

        Assert.Same(mediator, colleague.CurrentMediator);

        colleague.Report(new ValueChanged(5));

        Assert.Same(mediator, colleague.CurrentMediator);
    }

    /// <summary>
    /// Verifies that reporting uses this colleague as sender and does not copy the event payload.
    /// </summary>
    [Fact]
    public void Notify_PassesThisColleague_AndOriginalNotification()
    {
        var mediator = new CallbackMediator();
        var colleague = new ValueColleague(mediator);
        var notification = new ValueChanged(7);

        colleague.Report(notification);

        var call = Assert.Single(mediator.Calls);
        Assert.Same(colleague, call.Sender);
        Assert.Same(notification, call.Notification);
    }

    /// <summary>
    /// Verifies that the colleague validates null even when its mediator does not derive from the base class.
    /// </summary>
    [Fact]
    public void Notify_ThrowsArgumentNullException_BeforeCallingCustomMediator()
    {
        var mediator = new CallbackMediator();
        var colleague = new ValueColleague(mediator);

        Assert.Throws<ArgumentNullException>("notification", () => colleague.Report(null!));

        Assert.Empty(mediator.Calls);
    }

    /// <summary>
    /// Verifies that multiple colleagues share a mediator while preserving each sender's identity and state.
    /// </summary>
    [Fact]
    public void Notify_AllowsColleaguesToShareOneMediator()
    {
        var mediator = new CallbackMediator();
        var first = new ValueColleague(mediator);
        var second = new ValueColleague(mediator);

        first.ChangeValue(10);
        second.ChangeValue(20);

        Assert.Equal([first, second], mediator.Calls.Select(call => call.Sender));
        Assert.Equal([10, 20], mediator.Calls.Select(call => call.Notification.Value));
        Assert.Equal(10, first.Value);
        Assert.Equal(20, second.Value);
    }

    /// <summary>
    /// Verifies that a mediator can inspect the sender's current state and update another colleague synchronously.
    /// </summary>
    [Fact]
    public void Notify_CoordinatesPeers_WithoutDirectColleagueReferences()
    {
        var mediator = new CallbackMediator();
        var source = new ValueColleague(mediator);
        var target = new ValueColleague(mediator);
        mediator.Callback = (sender, notification) =>
        {
            Assert.Same(source, sender);
            Assert.Equal(source.Value, notification.Value);
            target.ApplyValue(notification.Value * 2);
        };

        source.ChangeValue(21);

        Assert.Equal(42, target.Value);
        Assert.Single(mediator.Calls);
    }

    /// <summary>
    /// Verifies that colleagues bound to different mediators never notify the other coordinator.
    /// </summary>
    [Fact]
    public void Notify_IsolatesDifferentMediators()
    {
        var firstMediator = new CallbackMediator();
        var secondMediator = new CallbackMediator();
        var first = new ValueColleague(firstMediator);
        _ = new ValueColleague(secondMediator);

        first.ChangeValue(1);

        Assert.Single(firstMediator.Calls);
        Assert.Empty(secondMediator.Calls);
    }

    /// <summary>
    /// Verifies that a coordinator failure propagates without rolling back colleague state or blocking later calls.
    /// </summary>
    [Fact]
    public void Notify_PropagatesOriginalException_WithoutRollingBackLocalState()
    {
        var expected = new InvalidOperationException("Coordination failed.");
        var mediator = new CallbackMediator { Callback = (_, _) => throw expected };
        var colleague = new ValueColleague(mediator);

        var actual = Assert.Throws<InvalidOperationException>(() => colleague.ChangeValue(5));

        Assert.Same(expected, actual);
        Assert.Equal(5, colleague.Value);
        mediator.Callback = null;
        colleague.ChangeValue(10);
        Assert.Equal(10, colleague.Value);
        Assert.Equal(2, mediator.Calls.Count);
    }

    private sealed record ValueChanged(int Value);

    private sealed class CallbackMediator : IMediator<ValueChanged>
    {
        public List<(object Sender, ValueChanged Notification)> Calls { get; } = [];

        public Action<object, ValueChanged>? Callback { get; set; }

        public void Notify(object sender, ValueChanged notification)
        {
            Calls.Add((sender, notification));
            Callback?.Invoke(sender, notification);
        }
    }

    private sealed class ValueColleague : Colleague<ValueChanged>
    {
        public ValueColleague(IMediator<ValueChanged> mediator) : base(mediator)
        {
        }

        public IMediator<ValueChanged> CurrentMediator
        {
            get { return Mediator; }
        }

        public int Value { get; private set; }

        public void Report(ValueChanged notification)
        {
            Notify(notification);
        }

        public void ChangeValue(int value)
        {
            Value = value;
            Notify(new ValueChanged(value));
        }

        public void ApplyValue(int value)
        {
            Value = value;
        }
    }
}
