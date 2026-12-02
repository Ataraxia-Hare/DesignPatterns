using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for the State contract and validated behavior dispatch.
/// </summary>
public class StateTests
{
    /// <summary>
    /// Verifies that a null context is rejected before concrete behavior is invoked.
    /// </summary>
    [Fact]
    public void Handle_ThrowsArgumentNullException_WithoutInvokingBehavior_WhenContextIsNull()
    {
        var calls = 0;
        var state = new CallbackState<object>(_ => calls++);

        Assert.Throws<ArgumentNullException>("context", () => state.Handle(null!));

        Assert.Equal(0, calls);
    }

    /// <summary>
    /// Verifies that dispatch invokes concrete behavior once with the exact original context.
    /// </summary>
    [Fact]
    public void Handle_PassesOriginalContext_ExactlyOnce()
    {
        var context = new object();
        var contexts = new List<object>();
        IState<object> state = new CallbackState<object>(contexts.Add);

        state.Handle(context);

        Assert.Same(context, Assert.Single(contexts));
    }

    /// <summary>
    /// Verifies that the same state can handle repeated requests for different contexts.
    /// </summary>
    [Fact]
    public void Handle_CanBeRepeated_AndDoesNotBindToOneContext()
    {
        var first = new object();
        var second = new object();
        var contexts = new List<object>();
        var state = new CallbackState<object>(contexts.Add);

        state.Handle(first);
        state.Handle(second);
        state.Handle(first);

        Assert.Collection(contexts,
            context => Assert.Same(first, context),
            context => Assert.Same(second, context),
            context => Assert.Same(first, context));
    }

    /// <summary>
    /// Verifies that concrete behavior exceptions propagate without wrapping.
    /// </summary>
    [Fact]
    public void Handle_PropagatesOriginalException()
    {
        var expected = new InvalidOperationException("State behavior failed.");
        var state = new CallbackState<object>(_ => throw expected);

        var actual = Assert.Throws<InvalidOperationException>(() => state.Handle(new object()));

        Assert.Same(expected, actual);
    }

    /// <summary>
    /// Verifies that neither a rejected context nor a failed handler disables subsequent requests.
    /// </summary>
    [Fact]
    public void Handle_CanSucceed_AfterValidationAndBehaviorFailures()
    {
        var calls = 0;
        var expected = new InvalidOperationException("First request failed.");
        var state = new CallbackState<object>(_ =>
        {
            calls++;
            if (calls == 1)
            {
                throw expected;
            }
        });

        Assert.Throws<ArgumentNullException>(() => state.Handle(null!));
        Assert.Same(expected, Assert.Throws<InvalidOperationException>(() => state.Handle(new object())));

        state.Handle(new object());

        Assert.Equal(2, calls);
    }

    /// <summary>
    /// Verifies that a state accepting a base context can be consumed through a narrower context contract.
    /// </summary>
    [Fact]
    public void IState_SupportsContravariantContexts()
    {
        var contexts = new List<object>();
        IState<object> generalState = new CallbackState<object>(contexts.Add);
        IState<string> stringState = generalState;
        var context = new string('s', 3);

        stringState.Handle(context);

        Assert.Same(context, Assert.Single(contexts));
    }

    private sealed class CallbackState<TContext> : State<TContext> where TContext : class
    {
        private readonly Action<TContext> _handle;

        public CallbackState(Action<TContext> handle)
        {
            _handle = handle;
        }

        protected override void OnHandle(TContext context)
        {
            _handle(context);
        }
    }
}
