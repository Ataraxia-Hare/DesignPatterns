using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests observer registration, synchronous snapshot delivery, failures and nested notifications.
/// </summary>
public class SubjectTests
{
    /// <summary>
    /// Verifies that a new subject has no observers and can notify an empty audience.
    /// </summary>
    [Fact]
    public void Constructor_CreatesEmptySubject()
    {
        var subject = new TestSubject<string>();

        subject.Publish("before registration");

        Assert.Equal(0, subject.ObserverCount);
    }

    /// <summary>
    /// Verifies that interface-based registration neither invokes, replays to nor disposes an observer.
    /// </summary>
    [Fact]
    public void AttachAndDetach_DoNotInvokeOrDisposeObserver()
    {
        var subject = new TestSubject<string>();
        ISubject<string> subscriptions = subject;
        var calls = new List<string>();
        var observer = new CallbackObserver<string>(calls.Add);
        subject.Publish("old");

        Assert.True(subscriptions.Attach(observer));
        Assert.Equal(1, subscriptions.ObserverCount);
        Assert.Empty(calls);

        subject.Publish("current");

        Assert.True(subscriptions.Detach(observer));
        Assert.Equal(0, subscriptions.ObserverCount);
        subject.Publish("after detach");
        Assert.Equal(new[] { "current" }, calls);
        Assert.False(observer.IsDisposed);
    }

    /// <summary>
    /// Verifies that duplicate registrations do not duplicate callbacks or alter attachment order.
    /// </summary>
    [Fact]
    public void Attach_DeduplicatesInstances_AndPreservesNotificationOrder()
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        var first = new CallbackObserver<string>(value => calls.Add($"first:{value}"));
        var second = new CallbackObserver<string>(value => calls.Add($"second:{value}"));

        Assert.True(subject.Attach(first));
        Assert.True(subject.Attach(second));
        Assert.False(subject.Attach(first));
        Assert.Equal(2, subject.ObserverCount);

        subject.Publish("message");

        Assert.Equal(new[] { "first:message", "second:message" }, calls);
    }

    /// <summary>
    /// Verifies that removing a missing or previously removed observer leaves the other registrations intact.
    /// </summary>
    [Fact]
    public void Detach_ReturnsFalseForMissingInstance_AndRemovesOnlyRequestedObserver()
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        var first = new CallbackObserver<string>(value => calls.Add($"first:{value}"));
        var second = new CallbackObserver<string>(value => calls.Add($"second:{value}"));
        var missing = new CallbackObserver<string>(value => calls.Add($"missing:{value}"));

        Assert.False(subject.Detach(missing));
        subject.Attach(first);
        subject.Attach(second);
        Assert.False(subject.Detach(missing));
        Assert.True(subject.Detach(first));
        Assert.False(subject.Detach(first));
        Assert.Equal(1, subject.ObserverCount);

        subject.Publish("message");

        Assert.Equal(new[] { "second:message" }, calls);
    }

    /// <summary>
    /// Verifies that attaching an observer again after detaching it places it last in future delivery.
    /// </summary>
    [Fact]
    public void Reattach_MovesObserverToEnd()
    {
        var subject = new TestSubject<int>();
        var calls = new List<string>();
        var first = new CallbackObserver<int>(_ => calls.Add("first"));
        var second = new CallbackObserver<int>(_ => calls.Add("second"));
        subject.Attach(first);
        subject.Attach(second);

        Assert.True(subject.Detach(first));
        Assert.True(subject.Attach(first));
        subject.Publish(0);

        Assert.Equal(2, subject.ObserverCount);
        Assert.Equal(new[] { "second", "first" }, calls);
    }

    /// <summary>
    /// Verifies that overridden equality cannot merge distinct observers or detach the wrong instance.
    /// </summary>
    [Fact]
    public void Registration_UsesReferenceIdentity_InsteadOfObserverEquality()
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        var first = new EqualObserver(value => calls.Add($"first:{value}"));
        var second = new EqualObserver(value => calls.Add($"second:{value}"));
        var missing = new EqualObserver(value => calls.Add($"missing:{value}"));
        Assert.True(first.Equals(second));

        Assert.True(subject.Attach(first));
        Assert.True(subject.Attach(second));
        Assert.False(subject.Attach(first));
        Assert.False(subject.Detach(missing));
        subject.Publish("both");
        Assert.True(subject.Detach(first));
        subject.Publish("remaining");

        Assert.Equal(1, subject.ObserverCount);
        Assert.Equal(new[] { "first:both", "second:both", "second:remaining" }, calls);
    }

    /// <summary>
    /// Verifies that null subscription arguments are rejected without changing registrations.
    /// </summary>
    /// <param name="attach">Whether to attempt attaching rather than detaching a null observer.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Registration_RejectsNull_WithoutChangingObservers(bool attach)
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        subject.Attach(new CallbackObserver<string>(calls.Add));

        Assert.Throws<ArgumentNullException>("observer", () =>
        {
            if (attach)
            {
                subject.Attach(null!);
            }
            else
            {
                subject.Detach(null!);
            }
        });

        Assert.Equal(1, subject.ObserverCount);
        subject.Publish("still attached");
        Assert.Equal(new[] { "still attached" }, calls);
    }

    /// <summary>
    /// Verifies that null notifications are rejected before delivery, even without any observers.
    /// </summary>
    /// <param name="attachObserver">Whether the subject has an observer at validation time.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Notify_RejectsNull_BeforeInvokingObservers(bool attachObserver)
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        if (attachObserver)
        {
            subject.Attach(new CallbackObserver<string>(calls.Add));
        }

        Assert.Throws<ArgumentNullException>("notification", () => subject.Publish(null!));

        Assert.Empty(calls);
        Assert.Equal(attachObserver ? 1 : 0, subject.ObserverCount);
        subject.Publish("valid");
        Assert.Equal(attachObserver ? new[] { "valid" } : Array.Empty<string>(), calls);
    }

    /// <summary>
    /// Verifies that every observer receives the exact original payload before publishing returns.
    /// </summary>
    [Fact]
    public void Notify_PassesOriginalInstanceSynchronously_ToEveryObserver()
    {
        var subject = new TestSubject<object>();
        var payload = new object();
        var first = new List<object>();
        var second = new List<object>();
        subject.Attach(new CallbackObserver<object>(first.Add));
        subject.Attach(new CallbackObserver<object>(second.Add));

        subject.Publish(payload);

        Assert.Same(payload, Assert.Single(first));
        Assert.Same(payload, Assert.Single(second));
    }

    /// <summary>
    /// Verifies that value-type notifications include their default value and are not deduplicated.
    /// </summary>
    [Fact]
    public void Notify_DeliversRepeatedAndDefaultValueTypeNotifications()
    {
        var subject = new TestSubject<int>();
        var calls = new List<int>();
        subject.Attach(new CallbackObserver<int>(calls.Add));

        subject.Publish(0);
        subject.Publish(42);
        subject.Publish(42);

        Assert.Equal(new[] { 0, 42, 42 }, calls);
    }

    /// <summary>
    /// Verifies that an observer accepting a wider type can subscribe to a more specific subject.
    /// </summary>
    [Fact]
    public void Attach_AcceptsContravariantObserver()
    {
        var subject = new TestSubject<string>();
        var calls = new List<object>();
        DesignPatterns.Behavioral.IObserver<object> observer = new CallbackObserver<object>(calls.Add);

        Assert.True(subject.Attach(observer));
        subject.Publish("specific");
        Assert.True(subject.Detach(observer));

        Assert.Equal("specific", Assert.Single(calls));
    }

    /// <summary>
    /// Verifies that each subject keeps independent registrations even when they share an observer.
    /// </summary>
    [Fact]
    public void Subjects_KeepIndependentRegistrations()
    {
        var first = new TestSubject<string>();
        var second = new TestSubject<string>();
        var calls = new List<string>();
        var observer = new CallbackObserver<string>(calls.Add);
        first.Attach(observer);
        second.Attach(observer);

        Assert.True(first.Detach(observer));
        first.Publish("ignored");
        second.Publish("second");

        Assert.Equal(0, first.ObserverCount);
        Assert.Equal(1, second.ObserverCount);
        Assert.Equal(new[] { "second" }, calls);
    }

    /// <summary>
    /// Verifies that observers attached from a callback start receiving notifications with the next snapshot.
    /// </summary>
    [Fact]
    public void Notify_DefersNewObservers_UntilNextNotification()
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        var late = new CallbackObserver<string>(value => calls.Add($"late:{value}"));
        subject.Attach(new CallbackObserver<string>(value =>
        {
            calls.Add($"first:{value}");
            subject.Attach(late);
            Assert.Equal(3, subject.ObserverCount);
        }));
        subject.Attach(new CallbackObserver<string>(value => calls.Add($"second:{value}")));

        subject.Publish("current");
        subject.Publish("next");

        Assert.Equal(new[]
        {
            "first:current", "second:current",
            "first:next", "second:next", "late:next",
        }, calls);
    }

    /// <summary>
    /// Verifies that detaching during a callback changes live registrations but not the current snapshot.
    /// </summary>
    /// <param name="detachSelf">Whether the first observer detaches itself rather than the second observer.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Notify_KeepsDetachedObserversInCurrentSnapshot(bool detachSelf)
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        var second = new CallbackObserver<string>(value => calls.Add($"second:{value}"));
        CallbackObserver<string>? first = null;
        first = new CallbackObserver<string>(value =>
        {
            calls.Add($"first:{value}");
            subject.Detach(detachSelf ? first! : second);
            Assert.Equal(1, subject.ObserverCount);
        });
        subject.Attach(first);
        subject.Attach(second);

        subject.Publish("current");
        subject.Publish("next");

        Assert.Equal(new[]
        {
            "first:current", "second:current",
            detachSelf ? "second:next" : "first:next",
        }, calls);
    }

    /// <summary>
    /// Verifies that detaching and reattaching during delivery neither duplicates nor reorders the current snapshot.
    /// </summary>
    [Fact]
    public void Notify_ReattachOnlyChangesFutureOrder()
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        var second = new CallbackObserver<string>(value => calls.Add($"second:{value}"));
        subject.Attach(new CallbackObserver<string>(value =>
        {
            calls.Add($"first:{value}");
            if (value == "current")
            {
                Assert.True(subject.Detach(second));
                Assert.True(subject.Attach(second));
            }
        }));
        subject.Attach(second);
        subject.Attach(new CallbackObserver<string>(value => calls.Add($"third:{value}")));

        subject.Publish("current");
        subject.Publish("next");

        Assert.Equal(new[]
        {
            "first:current", "second:current", "third:current",
            "first:next", "third:next", "second:next",
        }, calls);
    }

    /// <summary>
    /// Verifies that nested notifications run immediately with fresh registrations while the outer snapshot resumes.
    /// </summary>
    [Fact]
    public void Notify_DeliversNestedNotificationImmediately_WithIndependentSnapshot()
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        var second = new CallbackObserver<string>(value => calls.Add($"second:{value}"));
        var late = new CallbackObserver<string>(value => calls.Add($"late:{value}"));
        subject.Attach(new CallbackObserver<string>(value =>
        {
            calls.Add($"first:{value}");
            if (value == "outer")
            {
                subject.Detach(second);
                subject.Attach(late);
                subject.Publish("inner");
            }
        }));
        subject.Attach(second);

        subject.Publish("outer");
        subject.Publish("next");

        Assert.Equal(new[]
        {
            "first:outer", "first:inner", "late:inner", "second:outer",
            "first:next", "late:next",
        }, calls);
        Assert.Equal(2, subject.ObserverCount);
    }

    /// <summary>
    /// Verifies that the original callback exception stops delivery without damaging subsequent notifications.
    /// </summary>
    [Fact]
    public void Notify_PropagatesFirstException_StopsDelivery_AndAllowsRetry()
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        var expected = new InvalidOperationException("Observer failed.");
        var fail = true;
        subject.Attach(new CallbackObserver<string>(value => calls.Add($"first:{value}")));
        subject.Attach(new CallbackObserver<string>(value =>
        {
            calls.Add($"failing:{value}");
            if (fail)
            {
                throw expected;
            }
        }));
        subject.Attach(new CallbackObserver<string>(value => calls.Add($"last:{value}")));

        var actual = Assert.Throws<InvalidOperationException>(() => subject.Publish("failed"));

        Assert.Same(expected, actual);
        Assert.Equal(new[] { "first:failed", "failing:failed" }, calls);
        Assert.Equal(3, subject.ObserverCount);
        fail = false;
        subject.Publish("retry");
        Assert.Equal(new[]
        {
            "first:failed", "failing:failed",
            "first:retry", "failing:retry", "last:retry",
        }, calls);
    }

    /// <summary>
    /// Verifies that a callback failure does not roll back subscription changes made before the exception.
    /// </summary>
    [Fact]
    public void Notify_PreservesSubscriptionChanges_WhenCallbackThrows()
    {
        var subject = new TestSubject<string>();
        var calls = new List<string>();
        var expected = new InvalidOperationException("Changed subscriptions before failing.");
        var second = new CallbackObserver<string>(value => calls.Add($"second:{value}"));
        var late = new CallbackObserver<string>(value => calls.Add($"late:{value}"));
        CallbackObserver<string>? first = null;
        first = new CallbackObserver<string>(_ =>
        {
            subject.Detach(first!);
            subject.Detach(second);
            subject.Attach(late);
            throw expected;
        });
        subject.Attach(first);
        subject.Attach(second);

        var actual = Assert.Throws<InvalidOperationException>(() => subject.Publish("failed"));

        Assert.Same(expected, actual);
        Assert.Empty(calls);
        Assert.Equal(1, subject.ObserverCount);
        subject.Publish("next");
        Assert.Equal(new[] { "late:next" }, calls);
        Assert.False(first.IsDisposed);
        Assert.False(second.IsDisposed);
    }

    private sealed class TestSubject<TNotification> : Subject<TNotification> where TNotification : notnull
    {
        public void Publish(TNotification notification)
        {
            Notify(notification);
        }
    }

    private sealed class CallbackObserver<TNotification> : DesignPatterns.Behavioral.IObserver<TNotification>,
        IDisposable
        where TNotification : notnull
    {
        private readonly Action<TNotification> _update;

        public CallbackObserver(Action<TNotification> update)
        {
            _update = update;
        }

        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }

        public void Update(TNotification notification)
        {
            var validNotification = notification ?? throw new ArgumentNullException(nameof(notification));
            _update(validNotification);
        }
    }

    private sealed class EqualObserver : DesignPatterns.Behavioral.IObserver<string>
    {
        private readonly Action<string> _update;

        public EqualObserver(Action<string> update)
        {
            _update = update;
        }

        public void Update(string notification)
        {
            _update(notification);
        }

        public override bool Equals(object? obj)
        {
            return obj is EqualObserver;
        }

        public override int GetHashCode()
        {
            return 0;
        }
    }
}
