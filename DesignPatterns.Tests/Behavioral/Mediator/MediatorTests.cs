using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for mediator validation, synchronous dispatch and concrete coordination hooks.
/// </summary>
public class MediatorTests
{
    /// <summary>
    /// Verifies that constructing a mediator does not invoke its coordination hook.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotDispatchNotifications()
    {
        Assert.Empty(new RecordingMediator<string>().Calls);
    }

    /// <summary>
    /// Verifies that a missing sender is rejected before the coordination hook runs.
    /// </summary>
    [Fact]
    public void Notify_ThrowsArgumentNullException_WhenSenderIsNull()
    {
        var mediator = new RecordingMediator<string>();

        Assert.Throws<ArgumentNullException>("sender", () => mediator.Notify(null!, "changed"));

        Assert.Empty(mediator.Calls);
        mediator.Notify(new object(), "valid");
        Assert.Single(mediator.Calls);
    }

    /// <summary>
    /// Verifies that a missing reference-type event never reaches the coordination hook.
    /// </summary>
    [Fact]
    public void Notify_ThrowsArgumentNullException_WhenNotificationIsNull()
    {
        var mediator = new RecordingMediator<object>();
        var sender = new object();

        Assert.Throws<ArgumentNullException>("notification", () => mediator.Notify(sender, null!));

        Assert.Empty(mediator.Calls);
        mediator.Notify(sender, new object());
        Assert.Single(mediator.Calls);
    }

    /// <summary>
    /// Verifies that the interface dispatches the original sender and event exactly once before returning.
    /// </summary>
    [Fact]
    public void Notify_PassesOriginalArguments_SynchronouslyThroughInterface()
    {
        var concreteMediator = new RecordingMediator<object>();
        IMediator<object> mediator = concreteMediator;
        var sender = new object();
        var notification = new object();

        mediator.Notify(sender, notification);

        var call = Assert.Single(concreteMediator.Calls);
        Assert.Same(sender, call.Sender);
        Assert.Same(notification, call.Notification);
    }

    /// <summary>
    /// Verifies that the base class does not assign domain meaning to an empty event string.
    /// </summary>
    [Fact]
    public void Notify_AcceptsEmptyStringNotifications()
    {
        var mediator = new RecordingMediator<string>();

        mediator.Notify(new object(), string.Empty);

        Assert.Equal(string.Empty, Assert.Single(mediator.Calls).Notification);
    }

    /// <summary>
    /// Verifies that value-type events, including default and undefined values, reach the concrete mediator unchanged.
    /// </summary>
    /// <param name="value">The value of the enum event.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(99)]
    public void Notify_ForwardsValueTypeNotifications_WithoutImposingRoutingRules(int value)
    {
        var mediator = new RecordingMediator<ControlEvent>();
        var notification = (ControlEvent)value;

        mediator.Notify(new object(), notification);

        Assert.Equal(notification, Assert.Single(mediator.Calls).Notification);
    }

    /// <summary>
    /// Verifies that repeated notifications are not deduplicated and sender identities remain distinct.
    /// </summary>
    [Fact]
    public void Notify_DeliversEveryCall_FromDifferentSenders()
    {
        var mediator = new RecordingMediator<object>();
        var first = new object();
        var second = new object();
        var notification = new object();

        mediator.Notify(first, notification);
        mediator.Notify(second, notification);
        mediator.Notify(first, notification);

        Assert.Equal(new[] { first, second, first }, mediator.Calls.Select(call => call.Sender));
        Assert.All(mediator.Calls, call => Assert.Same(notification, call.Notification));
    }

    /// <summary>
    /// Verifies that a coordinator exception propagates unchanged without disabling subsequent notifications.
    /// </summary>
    [Fact]
    public void Notify_PropagatesOriginalException_AndAllowsLaterCalls()
    {
        var expected = new InvalidOperationException("Coordination failed.");
        var mediator = new RecordingMediator<string> { Callback = (_, _) => throw expected };
        var sender = new object();

        var actual = Assert.Throws<InvalidOperationException>(() => mediator.Notify(sender, "first"));

        Assert.Same(expected, actual);
        mediator.Callback = null;
        mediator.Notify(sender, "second");
        Assert.Equal(new[] { "first", "second" }, mediator.Calls.Select(call => call.Notification));
    }

    /// <summary>
    /// Verifies that nested notifications run immediately rather than being queued until the outer callback returns.
    /// </summary>
    [Fact]
    public void Notify_DeliversNestedNotifications_InCallStackOrder()
    {
        var mediator = new RecordingMediator<string>();
        var order = new List<string>();
        var outerSender = new object();
        var innerSender = new object();
        mediator.Callback = (_, notification) =>
        {
            order.Add($"enter:{notification}");
            if (notification == "outer")
            {
                mediator.Notify(innerSender, "inner");
            }

            order.Add($"exit:{notification}");
        };

        mediator.Notify(outerSender, "outer");

        Assert.Equal(new[] { "enter:outer", "enter:inner", "exit:inner", "exit:outer" }, order);
        Assert.Equal(new[] { outerSender, innerSender }, mediator.Calls.Select(call => call.Sender));
    }

    /// <summary>
    /// Verifies that a mediator of a wider notification type can be used through a narrower interface.
    /// </summary>
    [Fact]
    public void IMediator_SupportsContravariantNotificationTypes()
    {
        var concreteMediator = new RecordingMediator<object>();
        IMediator<string> mediator = concreteMediator;

        mediator.Notify(this, "changed");

        Assert.Equal("changed", Assert.Single(concreteMediator.Calls).Notification);
    }

    private enum ControlEvent
    {
        Changed,
        Clicked,
    }

    private sealed class RecordingMediator<TNotification> : Mediator<TNotification> where TNotification : notnull
    {
        public List<(object Sender, TNotification Notification)> Calls { get; } = new();

        public Action<object, TNotification>? Callback { get; set; }

        protected override void OnNotify(object sender, TNotification notification)
        {
            Calls.Add((sender, notification));
            Callback?.Invoke(sender, notification);
        }
    }
}
