using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for <see cref="DelegateStrategy{TInput, TResult}"/>.
/// </summary>
public class DelegateStrategyTests
{
    /// <summary>
    /// Verifies that a missing algorithm is rejected with the offending parameter name.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenAlgorithmIsNull()
    {
        Assert.Throws<ArgumentNullException>("algorithm", () => new DelegateStrategy<int, int>(null!));
    }

    /// <summary>
    /// Verifies that binding a delegate does not run it.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotInvokeAlgorithm()
    {
        var calls = 0;

        _ = new DelegateStrategy<int, int>(input =>
        {
            calls++;
            return input;
        });

        Assert.Equal(0, calls);
    }

    /// <summary>
    /// Verifies that the interface invokes the delegate once and preserves input and result identities.
    /// </summary>
    [Fact]
    public void Execute_InvokesDelegateOnce_WithOriginalInputAndResult()
    {
        var input = new object();
        var result = new object();
        var calls = 0;
        IStrategy<object, object> strategy = new DelegateStrategy<object, object>(value =>
        {
            calls++;
            Assert.Same(input, value);
            return result;
        });

        Assert.Same(result, strategy.Execute(input));
        Assert.Equal(1, calls);
    }

    /// <summary>
    /// Verifies that every execution invokes the same delegate with its current captured state.
    /// </summary>
    [Fact]
    public void Execute_UsesCurrentCapturedState_WithoutCaching()
    {
        var factor = 2;
        var calls = 0;
        var strategy = new DelegateStrategy<int, int>(input =>
        {
            calls++;
            return input * factor;
        });

        Assert.Equal(6, strategy.Execute(3));
        factor = 4;

        Assert.Equal(12, strategy.Execute(3));
        Assert.Equal(2, calls);
    }

    /// <summary>
    /// Verifies that nullable inputs and results are left to the delegate without adding validation.
    /// </summary>
    [Fact]
    public void Execute_PassesNullableValuesThroughUnchanged()
    {
        var calls = 0;
        var strategy = new DelegateStrategy<int?, int?>(input =>
        {
            calls++;
            return input;
        });

        Assert.Null(strategy.Execute(null));
        Assert.Equal(0, strategy.Execute(0));
        Assert.Equal(2, calls);
    }

    /// <summary>
    /// Verifies that the original exception propagates and a later call can still use the same delegate.
    /// </summary>
    [Fact]
    public void Execute_PropagatesOriginalException_WithoutPreventingLaterCalls()
    {
        var expected = new InvalidOperationException("Algorithm failed.");
        var calls = 0;
        var strategy = new DelegateStrategy<int, int>(input =>
        {
            calls++;
            return calls == 1 ? throw expected : input * 2;
        });

        var actual = Assert.Throws<InvalidOperationException>(() => strategy.Execute(3));

        Assert.Same(expected, actual);
        Assert.Equal(6, strategy.Execute(3));
        Assert.Equal(2, calls);
    }
}
