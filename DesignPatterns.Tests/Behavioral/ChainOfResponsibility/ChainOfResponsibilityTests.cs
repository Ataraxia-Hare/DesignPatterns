using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for ordered, first-match request handling with <see cref="Handler{TRequest,TResult}"/>.
/// </summary>
public class ChainOfResponsibilityTests
{
    /// <summary>
    /// Verifies that constructing a chain does not invoke any handler.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotProcessRequests()
    {
        var tail = new RecordingHandler<object, object>(_ => (true, new object()));
        var head = new RecordingHandler<object, object>(_ => (false, new object()), tail);

        Assert.Empty(head.Requests);
        Assert.Empty(tail.Requests);
    }

    /// <summary>
    /// Verifies that null requests are rejected before invoking any callback.
    /// </summary>
    [Fact]
    public void TryHandle_ThrowsArgumentNullException_WhenRequestIsNull()
    {
        var tail = new RecordingHandler<object, object>(_ => (true, new object()));
        var head = new RecordingHandler<object, object>(_ => (false, new object()), tail);

        Assert.Throws<ArgumentNullException>("request", () => head.TryHandle(null!, out _));

        Assert.Empty(head.Requests);
        Assert.Empty(tail.Requests);
    }

    /// <summary>
    /// Verifies that a standalone handler can accept a request without a successor.
    /// </summary>
    [Fact]
    public void TryHandle_ReturnsOriginalResult_WhenStandaloneHandlerAccepts()
    {
        var expected = new object();
        var handler = new RecordingHandler<object, object>(_ => (true, expected));

        var handled = handler.TryHandle(new object(), out var result);

        Assert.True(handled);
        Assert.Same(expected, result);
        Assert.Single(handler.Requests);
    }

    /// <summary>
    /// Verifies that a declined standalone request returns the default reference result.
    /// </summary>
    [Fact]
    public void TryHandle_ReturnsFalseAndDefault_WhenStandaloneHandlerDeclines()
    {
        var handler = new RecordingHandler<object, object>(_ => (false, new object()));

        var handled = handler.TryHandle(new object(), out var result);

        Assert.False(handled);
        Assert.Null(result);
        Assert.Single(handler.Requests);
    }

    /// <summary>
    /// Verifies traversal order and short-circuiting at each position, including an entirely declined chain.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(-1)]
    public void TryHandle_VisitsHandlersInOrder_UntilFirstAcceptance(int acceptingIndex)
    {
        var visited = new List<int>();
        Handler<string, int>? chain = null;
        for (var index = 2; index >= 0; index--)
        {
            var position = index;
            chain = new RecordingHandler<string, int>(_ =>
            {
                visited.Add(position);
                return (position == acceptingIndex, position + 10);
            }, chain);
        }

        var handled = chain!.TryHandle("request", out var result);

        Assert.Equal(acceptingIndex >= 0, handled);
        Assert.Equal(Enumerable.Range(0, acceptingIndex < 0 ? 3 : acceptingIndex + 1), visited);
        Assert.Equal(acceptingIndex < 0 ? 0 : acceptingIndex + 10, result);
    }

    /// <summary>
    /// Verifies that a successful handler prevents even an eligible successor from running.
    /// </summary>
    [Fact]
    public void TryHandle_DoesNotInvokeSuccessor_WhenCurrentHandlerAccepts()
    {
        var tail = new RecordingHandler<string, string>(_ => throw new InvalidOperationException("Not reached."));
        var head = new RecordingHandler<string, string>(_ => (true, "first"), tail);

        Assert.True(head.TryHandle("request", out var result));

        Assert.Equal("first", result);
        Assert.Empty(tail.Requests);
    }

    /// <summary>
    /// Verifies that every visited handler receives the same reference-type request.
    /// </summary>
    [Fact]
    public void TryHandle_ForwardsOriginalRequestInstance()
    {
        var request = new object();
        var tail = new RecordingHandler<object, object>(value => (true, value));
        var head = new RecordingHandler<object, object>(_ => (false, new object()), tail);

        Assert.True(head.TryHandle(request, out var result));

        Assert.Same(request, Assert.Single(head.Requests));
        Assert.Same(request, Assert.Single(tail.Requests));
        Assert.Same(request, result);
    }

    /// <summary>
    /// Verifies that the accepting callback's result replaces a declining callback's output.
    /// </summary>
    [Fact]
    public void TryHandle_DiscardsDeclinedResults_WhenSuccessorAccepts()
    {
        var expected = new object();
        var tail = new RecordingHandler<object, object>(_ => (true, expected));
        var head = new RecordingHandler<object, object>(_ => (false, new object()), tail);

        Assert.True(head.TryHandle(new object(), out var result));

        Assert.Same(expected, result);
    }

    /// <summary>
    /// Verifies that no ignored callback output escapes when every handler declines.
    /// </summary>
    [Fact]
    public void TryHandle_ResetsResultToDefault_WhenEveryHandlerDeclines()
    {
        var tail = new RecordingHandler<int, int>(_ => (false, 99));
        var head = new RecordingHandler<int, int>(_ => (false, 42), tail);

        Assert.False(head.TryHandle(5, out var result));

        Assert.Equal(0, result);
        Assert.Equal(5, Assert.Single(head.Requests));
        Assert.Equal(5, Assert.Single(tail.Requests));
    }

    /// <summary>
    /// Verifies that a successful default value is distinguished from an unhandled request.
    /// </summary>
    [Fact]
    public void TryHandle_AllowsDefaultValueResult_WhenAccepted()
    {
        var tail = new RecordingHandler<int, int>(_ => (true, 100));
        var head = new RecordingHandler<int, int>(_ => (true, 0), tail);

        Assert.True(head.TryHandle(0, out var result));

        Assert.Equal(0, result);
        Assert.Equal(0, Assert.Single(head.Requests));
        Assert.Empty(tail.Requests);
    }

    /// <summary>
    /// Verifies that nullable result types can successfully return null without forwarding.
    /// </summary>
    [Fact]
    public void TryHandle_AllowsNullResult_WhenResultTypeIsNullable()
    {
        var tail = new RecordingHandler<string, string?>(_ => (true, "later"));
        var head = new RecordingHandler<string, string?>(_ => (true, null), tail);

        Assert.True(head.TryHandle("request", out var result));

        Assert.Null(result);
        Assert.Empty(tail.Requests);
    }

    /// <summary>
    /// Verifies that repeated requests start at the head instead of retaining a traversal cursor.
    /// </summary>
    [Fact]
    public void TryHandle_RestartsAtHead_ForEveryRequest()
    {
        var tail = new RecordingHandler<string, string>(request => (true, request));
        var head = new RecordingHandler<string, string>(_ => (false, "ignored"), tail);

        Assert.True(head.TryHandle("first", out var first));
        Assert.True(head.TryHandle("second", out var second));

        Assert.Equal("first", first);
        Assert.Equal("second", second);
        Assert.Equal(new[] { "first", "second" }, head.Requests);
        Assert.Equal(new[] { "first", "second" }, tail.Requests);
    }

    /// <summary>
    /// Verifies that a previous miss is not cached and current handler state is consulted again.
    /// </summary>
    [Fact]
    public void TryHandle_CanAcceptAfterPreviouslyDeclining()
    {
        var accepts = false;
        var handler = new RecordingHandler<string, string>(request => (accepts, request));

        Assert.False(handler.TryHandle("first", out var first));
        Assert.Null(first);
        accepts = true;

        Assert.True(handler.TryHandle("second", out var second));
        Assert.Equal("second", second);
        Assert.Equal(2, handler.Requests.Count);
    }

    /// <summary>
    /// Verifies that invoking a tail directly does not invoke handlers preceding it.
    /// </summary>
    [Fact]
    public void TryHandle_StartsAtInvokedHandler_WhenCalledOnTail()
    {
        var tail = new RecordingHandler<string, string>(_ => (true, "tail"));
        var head = new RecordingHandler<string, string>(_ => (true, "head"), tail);

        Assert.True(tail.TryHandle("request", out var result));

        Assert.Equal("tail", result);
        Assert.Empty(head.Requests);
        Assert.Single(tail.Requests);
    }

    /// <summary>
    /// Verifies that constructing another head does not replace or detach a shared tail.
    /// </summary>
    [Fact]
    public void TryHandle_AllowsMultipleHeadsToShareTail()
    {
        var tail = new RecordingHandler<string, string>(request => (true, request));
        var first = new RecordingHandler<string, string>(_ => (false, "ignored"), tail);
        var second = new RecordingHandler<string, string>(_ => (false, "ignored"), tail);

        Assert.True(first.TryHandle("one", out var firstResult));
        Assert.True(second.TryHandle("two", out var secondResult));
        Assert.True(first.TryHandle("three", out var thirdResult));

        Assert.Equal("one", firstResult);
        Assert.Equal("two", secondResult);
        Assert.Equal("three", thirdResult);
        Assert.Equal(new[] { "one", "three" }, first.Requests);
        Assert.Equal(new[] { "two" }, second.Requests);
        Assert.Equal(new[] { "one", "two", "three" }, tail.Requests);
    }

    /// <summary>
    /// Verifies that callback exceptions propagate unchanged and stop traversal at the failing handler.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TryHandle_PropagatesOriginalException_AndSkipsRemainingHandlers(bool failAtSuccessor)
    {
        var expected = new InvalidOperationException("Handler failed.");
        var tail = new RecordingHandler<object, object>(_ => (true, new object()));
        var failing = new RecordingHandler<object, object>(_ => throw expected, tail);
        var head = failAtSuccessor
            ? new RecordingHandler<object, object>(_ => (false, new object()), failing)
            : failing;

        var actual = Assert.Throws<InvalidOperationException>(() => head.TryHandle(new object(), out _));

        Assert.Same(expected, actual);
        Assert.Single(failing.Requests);
        Assert.Empty(tail.Requests);
        if (failAtSuccessor)
        {
            Assert.Single(head.Requests);
        }
    }

    /// <summary>
    /// Verifies that an exception does not leave traversal state behind or alter successor links.
    /// </summary>
    [Fact]
    public void TryHandle_CanBeRetried_AfterCallbackFailure()
    {
        var fails = true;
        var tail = new RecordingHandler<string, string>(request => (true, request));
        var head = new RecordingHandler<string, string>(_ =>
            fails ? throw new InvalidOperationException("Try again.") : (false, "ignored"), tail);

        Assert.Throws<InvalidOperationException>(() => head.TryHandle("failed", out _));
        fails = false;

        Assert.True(head.TryHandle("retried", out var result));
        Assert.Equal("retried", result);
        Assert.Equal(new[] { "failed", "retried" }, head.Requests);
        Assert.Equal(new[] { "retried" }, tail.Requests);
    }

    /// <summary>
    /// Verifies that a request sees receiver state at invocation time instead of a construction-time copy.
    /// </summary>
    [Fact]
    public void TryHandle_DoesNotCopyMutableRequest()
    {
        var request = new List<int> { 1 };
        var tail = new RecordingHandler<List<int>, int>(value => (true, value.Count));
        var head = new RecordingHandler<List<int>, int>(_ => (false, -1), tail);
        request.Add(2);

        Assert.True(head.TryHandle(request, out var result));

        Assert.Equal(2, result);
        Assert.Same(request, Assert.Single(tail.Requests));
    }

    /// <summary>
    /// Verifies that long chains complete iteratively, whether the tail accepts or declines.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TryHandle_TraversesLongChain_WithoutRecursiveForwarding(bool tailAccepts)
    {
        var handlers = new List<CountingHandler> { new(tailAccepts) };
        for (var index = 0; index < 50_000; index++)
        {
            handlers.Add(new CountingHandler(false, handlers[^1]));
        }

        var handled = handlers[^1].TryHandle(42, out var result);

        Assert.Equal(tailAccepts, handled);
        Assert.Equal(tailAccepts ? 42 : 0, result);
        Assert.All(handlers, handler => Assert.Equal(1, handler.CallCount));
    }

    private sealed class RecordingHandler<TRequest, TResult> : Handler<TRequest, TResult> where TRequest : notnull
    {
        private readonly Func<TRequest, (bool Handled, TResult Result)> _callback;

        public RecordingHandler(Func<TRequest, (bool Handled, TResult Result)> callback,
            Handler<TRequest, TResult>? next = null) : base(next)
        {
            _callback = callback;
        }

        public List<TRequest> Requests { get; } = new();

        protected override bool TryHandleCore(TRequest request, out TResult result)
        {
            Requests.Add(request);
            var outcome = _callback(request);
            result = outcome.Result;
            return outcome.Handled;
        }
    }

    private sealed class CountingHandler : Handler<int, int>
    {
        private readonly bool _accepts;

        public CountingHandler(bool accepts, Handler<int, int>? next = null) : base(next)
        {
            _accepts = accepts;
        }

        public int CallCount { get; private set; }

        protected override bool TryHandleCore(int request, out int result)
        {
            CallCount++;
            result = request;
            return _accepts;
        }
    }
}
