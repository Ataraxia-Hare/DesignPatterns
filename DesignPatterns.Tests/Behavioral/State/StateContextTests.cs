using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for State context binding, explicit transitions and state-dependent behavior.
/// </summary>
public class StateContextTests
{
    /// <summary>
    /// Verifies that construction requires a non-null initial state.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenInitialStateIsNull()
    {
        Assert.Throws<ArgumentNullException>("initialState", () => new RequestContext(null!));
    }

    /// <summary>
    /// Verifies that construction retains the exact initial state without invoking its behavior.
    /// </summary>
    [Fact]
    public void Constructor_RetainsOriginalState_WithoutHandlingRequest()
    {
        var calls = 0;
        var state = new CallbackState(_ => calls++);

        var context = new RequestContext(state);

        Assert.Same(state, context.State);
        Assert.Equal(0, calls);
    }

    /// <summary>
    /// Verifies that a rejected transition leaves the previous state usable.
    /// </summary>
    [Fact]
    public void ChangeState_ThrowsArgumentNullException_AndRetainsCurrentState_WhenStateIsNull()
    {
        var calls = 0;
        var state = new CallbackState(_ => calls++);
        var context = new RequestContext(state);

        Assert.Throws<ArgumentNullException>("state", () => context.TransitionTo(null!));

        Assert.Same(state, context.State);
        context.Request();
        Assert.Equal(1, calls);
    }

    /// <summary>
    /// Verifies that transitions replace the state without invoking either handler.
    /// </summary>
    [Fact]
    public void ChangeState_RetainsExactReplacement_WithoutHandlingRequest()
    {
        var calls = 0;
        var initial = new CallbackState(_ => calls++);
        var replacement = new CallbackState(_ => calls++);
        var context = new RequestContext(initial);

        context.TransitionTo(replacement);

        Assert.Same(replacement, context.State);
        Assert.Equal(0, calls);
    }

    /// <summary>
    /// Verifies that explicitly selecting the current state is allowed and does not execute it.
    /// </summary>
    [Fact]
    public void ChangeState_AcceptsCurrentInstance_WithoutHandlingRequest()
    {
        var calls = 0;
        var state = new CallbackState(_ => calls++);
        var context = new RequestContext(state);

        context.TransitionTo(state);

        Assert.Same(state, context.State);
        Assert.Equal(0, calls);
    }

    /// <summary>
    /// Verifies that distinct state references are replaced even when their value equality reports a match.
    /// </summary>
    [Fact]
    public void ChangeState_UsesSuppliedInstance_RatherThanValueEquality()
    {
        var initial = new EqualState();
        var replacement = new EqualState();
        var context = new RequestContext(initial);

        context.TransitionTo(replacement);

        Assert.Same(replacement, context.State);
    }

    /// <summary>
    /// Verifies that the same operation dispatches to the selected state with the original context.
    /// </summary>
    [Fact]
    public void Request_ChangesBehavior_AfterAnExternalTransition()
    {
        var calls = new List<string>();
        RequestContext? receivedContext = null;
        var first = new CallbackState(context =>
        {
            receivedContext = context;
            calls.Add("first");
        });
        var second = new DirectState(context =>
        {
            Assert.Same(receivedContext, context);
            calls.Add("second");
        });
        var context = new RequestContext(first);

        context.Request();
        context.TransitionTo(second);
        context.Request();

        Assert.Same(context, receivedContext);
        Assert.Equal(new[] { "first", "second" }, calls);
    }

    /// <summary>
    /// Verifies that a state-driven transition is immediate but does not interrupt or redispatch the running handler.
    /// </summary>
    [Fact]
    public void Request_ContinuesOriginalHandler_AfterAStateDrivenTransition()
    {
        var calls = new List<string>();
        var second = new CallbackState(_ => calls.Add("second"));
        var first = new CallbackState(context =>
        {
            calls.Add("first before transition");
            context.TransitionTo(second);
            Assert.Same(second, context.State);
            calls.Add("first after transition");
        });
        var context = new RequestContext(first);

        context.Request();

        Assert.Equal(new[] { "first before transition", "first after transition" }, calls);

        context.Request();

        Assert.Equal(new[] { "first before transition", "first after transition", "second" }, calls);
    }

    /// <summary>
    /// Verifies that reusable states can form a cycle without resetting context-specific data.
    /// </summary>
    [Fact]
    public void Request_CanCycleThroughStates_WhilePreservingContextData()
    {
        var calls = new List<string>();
        var first = new CallbackState(context =>
        {
            calls.Add("first");
            context.Value++;
            context.TransitionTo(context.NextState!);
        });
        var second = new CallbackState(context =>
        {
            calls.Add("second");
            context.Value += 10;
            context.TransitionTo(first);
        });
        var context = new RequestContext(first) { NextState = second, Value = 100 };

        context.Request();
        context.Request();
        context.Request();

        Assert.Equal(new[] { "first", "second", "first" }, calls);
        Assert.Equal(112, context.Value);
        Assert.Same(second, context.State);
    }

    /// <summary>
    /// Verifies that sharing stateless behavior does not couple the current state or data of separate contexts.
    /// </summary>
    [Fact]
    public void Request_CanShareState_WithoutCouplingContexts()
    {
        var replacement = new CallbackState(context => context.Value += 10);
        var shared = new CallbackState(context =>
        {
            context.Value++;
            context.TransitionTo(replacement);
        });
        var first = new RequestContext(shared);
        var second = new RequestContext(shared) { Value = 100 };

        first.Request();

        Assert.Same(replacement, first.State);
        Assert.Same(shared, second.State);
        Assert.Equal(1, first.Value);
        Assert.Equal(100, second.Value);

        second.Request();
        first.Request();

        Assert.Equal(11, first.Value);
        Assert.Equal(101, second.Value);
        Assert.Same(replacement, second.State);
    }

    /// <summary>
    /// Verifies that a failing handler is not wrapped and that later requests can retry the same state.
    /// </summary>
    [Fact]
    public void Request_PropagatesOriginalException_AndAllowsRetry()
    {
        var expected = new InvalidOperationException("Request failed.");
        var attempts = 0;
        var state = new CallbackState(context =>
        {
            attempts++;
            if (attempts == 1)
            {
                throw expected;
            }

            context.Value++;
        });
        var context = new RequestContext(state);

        var actual = Assert.Throws<InvalidOperationException>(context.Request);

        Assert.Same(expected, actual);
        Assert.Same(state, context.State);
        context.Request();
        Assert.Equal(1, context.Value);
        Assert.Equal(2, attempts);
    }

    /// <summary>
    /// Verifies that exceptions do not roll back transitions or other effects already performed by a handler.
    /// </summary>
    [Fact]
    public void Request_DoesNotRollBackTransition_WhenHandlerThrowsAfterChangingState()
    {
        var expected = new InvalidOperationException("Failed after transition.");
        var replacement = new CallbackState(context => context.Value += 10);
        var initial = new CallbackState(context =>
        {
            context.Value++;
            context.TransitionTo(replacement);
            throw expected;
        });
        var context = new RequestContext(initial);

        var actual = Assert.Throws<InvalidOperationException>(context.Request);

        Assert.Same(expected, actual);
        Assert.Same(replacement, context.State);
        Assert.Equal(1, context.Value);

        context.Request();

        Assert.Equal(11, context.Value);
    }

    /// <summary>
    /// Verifies that a context can use a domain-specific state contract rather than the single-request interface.
    /// </summary>
    [Fact]
    public void StateContext_SupportsDomainSpecificOperations_AndResults()
    {
        var context = new TextContext(new UpperCaseState());

        Assert.Equal("STATE", context.Format("State"));

        context.TransitionTo(new LowerCaseState());

        Assert.Equal("state", context.Format("State"));
    }

    private sealed class RequestContext : StateContext<IState<RequestContext>>
    {
        public RequestContext(IState<RequestContext> initialState) : base(initialState)
        {
        }

        public IState<RequestContext> State
        {
            get { return CurrentState; }
        }

        public IState<RequestContext>? NextState { get; init; }

        public int Value { get; set; }

        public void TransitionTo(IState<RequestContext> state)
        {
            ChangeState(state);
        }

        public void Request()
        {
            CurrentState.Handle(this);
        }
    }

    private sealed class CallbackState : State<RequestContext>
    {
        private readonly Action<RequestContext> _handle;

        public CallbackState(Action<RequestContext> handle)
        {
            _handle = handle;
        }

        protected override void OnHandle(RequestContext context)
        {
            _handle(context);
        }
    }

    private sealed class DirectState : IState<RequestContext>
    {
        private readonly Action<RequestContext> _handle;

        public DirectState(Action<RequestContext> handle)
        {
            _handle = handle;
        }

        public void Handle(RequestContext context)
        {
            _handle(context);
        }
    }

    private sealed class EqualState : IState<RequestContext>
    {
        public void Handle(RequestContext context)
        {
            context.Value++;
        }

        public override bool Equals(object? obj)
        {
            return obj is EqualState;
        }

        public override int GetHashCode()
        {
            return 0;
        }
    }

    private interface ITextState
    {
        string Format(string text);
    }

    private sealed class TextContext : StateContext<ITextState>
    {
        public TextContext(ITextState initialState) : base(initialState)
        {
        }

        public string Format(string text)
        {
            return CurrentState.Format(text);
        }

        public void TransitionTo(ITextState state)
        {
            ChangeState(state);
        }
    }

    private sealed class UpperCaseState : ITextState
    {
        public string Format(string text)
        {
            return text.ToUpperInvariant();
        }
    }

    private sealed class LowerCaseState : ITextState
    {
        public string Format(string text)
        {
            return text.ToLowerInvariant();
        }
    }
}
