using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for the Strategy contract and <see cref="StrategyContext{TInput,TResult}"/>.
/// </summary>
public class StrategyContextTests
{
    /// <summary>
    /// Verifies that a context requires an initial strategy.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenStrategyIsNull()
    {
        Assert.Throws<ArgumentNullException>("strategy", () => new StrategyContext<int, int>(null!));
    }

    /// <summary>
    /// Verifies that construction retains the supplied strategy without executing it.
    /// </summary>
    [Fact]
    public void Constructor_RetainsExactStrategy_WithoutExecutingIt()
    {
        var strategy = new MultiplyingStrategy(2);

        var context = new StrategyContext<int, int>(strategy);

        Assert.Same(strategy, context.Strategy);
        Assert.Empty(strategy.Inputs);
    }

    /// <summary>
    /// Verifies that each execution forwards its input exactly once to the selected algorithm.
    /// </summary>
    [Fact]
    public void Execute_ForwardsEachInputOnce_AndReturnsStrategyResults()
    {
        var strategy = new MultiplyingStrategy(2);
        var context = new StrategyContext<int, int>(strategy);

        Assert.Equal(6, context.Execute(3));
        Assert.Equal(-2, context.Execute(-1));
        Assert.Equal(0, context.Execute(0));
        Assert.Equal(new[] { 3, -1, 0 }, strategy.Inputs);
    }

    /// <summary>
    /// Verifies that repeated inputs are evaluated against current strategy state rather than cached results.
    /// </summary>
    [Fact]
    public void Execute_UsesCurrentStrategyState_WithoutCaching()
    {
        var strategy = new MultiplyingStrategy(2);
        var context = new StrategyContext<int, int>(strategy);

        Assert.Equal(6, context.Execute(3));
        strategy.Factor = 4;

        Assert.Equal(12, context.Execute(3));
        Assert.Equal(new[] { 3, 3 }, strategy.Inputs);
    }

    /// <summary>
    /// Verifies that neither input nor result objects are copied.
    /// </summary>
    [Fact]
    public void Execute_PassesInputAndResultReferencesThroughUnchanged()
    {
        var input = new object();
        var result = new object();
        var context = new StrategyContext<object, object>(new DelegateStrategy<object, object>(value =>
        {
            Assert.Same(input, value);
            return result;
        }));

        Assert.Same(result, context.Execute(input));
    }

    /// <summary>
    /// Verifies that strategies, rather than the context, decide whether null inputs and results are valid.
    /// </summary>
    [Fact]
    public void Execute_AllowsNullInputAndResult_WhenStrategySupportsThem()
    {
        var called = false;
        var context = new StrategyContext<string?, string?>(new DelegateStrategy<string?, string?>(input =>
        {
            called = true;
            Assert.Null(input);
            return null;
        }));

        Assert.Null(context.Execute(null));
        Assert.True(called);
    }

    /// <summary>
    /// Verifies that selecting a replacement retains it without invoking either algorithm.
    /// </summary>
    [Fact]
    public void Strategy_Setter_RetainsReplacement_WithoutExecutingEitherStrategy()
    {
        var first = new MultiplyingStrategy(2);
        var second = new MultiplyingStrategy(3);
        var context = new StrategyContext<int, int>(first)
        {
            Strategy = second
        };

        Assert.Same(second, context.Strategy);
        Assert.Empty(first.Inputs);
        Assert.Empty(second.Inputs);
    }

    /// <summary>
    /// Verifies that rejecting null leaves the current strategy usable.
    /// </summary>
    [Fact]
    public void Strategy_Setter_ThrowsArgumentNullException_WithoutChangingCurrentStrategy()
    {
        var strategy = new MultiplyingStrategy(2);
        var context = new StrategyContext<int, int>(strategy);

        Assert.Throws<ArgumentNullException>("value", () => context.Strategy = null!);

        Assert.Same(strategy, context.Strategy);
        Assert.Equal(6, context.Execute(3));
    }

    /// <summary>
    /// Verifies that assigning the current strategy is allowed without invoking or resetting it.
    /// </summary>
    [Fact]
    public void Strategy_Setter_AllowsCurrentInstance_WithoutExecutingIt()
    {
        var strategy = new MultiplyingStrategy(2);
        var context = new StrategyContext<int, int>(strategy);
        context.Execute(1);

        context.Strategy = strategy;

        Assert.Same(strategy, context.Strategy);
        Assert.Equal(new[] { 1 }, strategy.Inputs);
        Assert.Equal(4, context.Execute(2));
    }

    /// <summary>
    /// Verifies that a switch affects subsequent calls and a previous strategy can be reused with its state intact.
    /// </summary>
    [Fact]
    public void Strategy_Setter_RoutesSubsequentCalls_AndAllowsSwitchingBack()
    {
        var first = new MultiplyingStrategy(2);
        var second = new MultiplyingStrategy(3);
        var context = new StrategyContext<int, int>(first);

        Assert.Equal(4, context.Execute(2));
        context.Strategy = second;
        Assert.Equal(6, context.Execute(2));
        context.Strategy = first;
        Assert.Equal(8, context.Execute(4));

        Assert.Equal(new[] { 2, 4 }, first.Inputs);
        Assert.Equal(new[] { 2 }, second.Inputs);
    }

    /// <summary>
    /// Verifies that contexts can share one strategy while selecting replacements independently.
    /// </summary>
    [Fact]
    public void Strategy_CanBeShared_WithoutCouplingContextSelections()
    {
        var shared = new MultiplyingStrategy(2);
        var first = new StrategyContext<int, int>(shared);
        var second = new StrategyContext<int, int>(shared);

        Assert.Equal(2, first.Execute(1));
        Assert.Equal(4, second.Execute(2));
        first.Strategy = new MultiplyingStrategy(3);

        Assert.Equal(9, first.Execute(3));
        Assert.Equal(8, second.Execute(4));
        Assert.Same(shared, second.Strategy);
        Assert.Equal(new[] { 1, 2, 4 }, shared.Inputs);
    }

    /// <summary>
    /// Verifies that replacing a strategy does not dispose caller-owned instances.
    /// </summary>
    [Fact]
    public void Strategy_Setter_DoesNotDisposeStrategies()
    {
        using var first = new MultiplyingStrategy(2);
        using var second = new MultiplyingStrategy(3);
        var context = new StrategyContext<int, int>(first)
        {
            Strategy = second
        };

        Assert.False(first.IsDisposed);
        Assert.False(second.IsDisposed);
        Assert.Equal(4, first.Execute(2));
        Assert.Equal(6, context.Execute(2));
    }

    /// <summary>
    /// Verifies that execution failures propagate unchanged without replacing the selected algorithm.
    /// </summary>
    [Fact]
    public void Execute_PropagatesOriginalException_AndAllowsRecovery()
    {
        var expected = new InvalidOperationException("Algorithm failed.");
        var strategy = new DelegateStrategy<int, int>(_ => throw expected);
        var context = new StrategyContext<int, int>(strategy);

        var actual = Assert.Throws<InvalidOperationException>(() => context.Execute(1));

        Assert.Same(expected, actual);
        Assert.Same(strategy, context.Strategy);

        context.Strategy = new MultiplyingStrategy(2);
        Assert.Equal(6, context.Execute(3));
    }

    /// <summary>
    /// Verifies that a strategy may select its successor without changing the result of the current call.
    /// </summary>
    [Fact]
    public void Execute_UsesOriginalStrategy_WhenItSelectsAReplacementDuringExecution()
    {
        StrategyContext<int, int>? context = null;
        var replacement = new MultiplyingStrategy(3);
        var initial = new DelegateStrategy<int, int>(input =>
        {
            context!.Strategy = replacement;
            return input * 2;
        });
        context = new StrategyContext<int, int>(initial);

        Assert.Equal(8, context.Execute(4));
        Assert.Same(replacement, context.Strategy);
        Assert.Empty(replacement.Inputs);
        Assert.Equal(12, context.Execute(4));
        Assert.Equal(new[] { 4 }, replacement.Inputs);
    }

    /// <summary>
    /// Verifies that a more general input and a more specific result can fulfil the same strategy contract.
    /// </summary>
    [Fact]
    public void IStrategy_SupportsContravariantInput_AndCovariantResult()
    {
        IStrategy<object, string> original = new DelegateStrategy<object, string>(input => $"Value: {input}");
        IStrategy<string, object> compatible = original;
        var context = new StrategyContext<string, object>(compatible);

        Assert.Equal("Value: example", context.Execute("example"));
    }

    private sealed class MultiplyingStrategy : IStrategy<int, int>, IDisposable
    {
        public MultiplyingStrategy(int factor)
        {
            Factor = factor;
        }

        public int Factor { get; set; }

        public List<int> Inputs { get; } = new();

        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }

        public int Execute(int input)
        {
            Inputs.Add(input);
            return input * Factor;
        }
    }
}
