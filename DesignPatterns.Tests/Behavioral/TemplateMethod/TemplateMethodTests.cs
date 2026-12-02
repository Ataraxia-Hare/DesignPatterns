using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for the fixed template skeleton, optional hooks and execution contracts.
/// </summary>
public class TemplateMethodTests
{
    /// <summary>
    /// Verifies that constructing a template does not invoke any algorithm steps.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotExecuteSteps()
    {
        var template = new RecordingTemplate<string, string>(input => input);

        Assert.Empty(template.Steps);
        Assert.Empty(template.Inputs);
        Assert.Empty(template.Completions);
    }

    /// <summary>
    /// Verifies that subclasses customize steps rather than overriding the public algorithm.
    /// </summary>
    [Fact]
    public void Execute_IsNonVirtual_OnAbstractBaseClass()
    {
        var type = typeof(TemplateMethod<object, object>);
        var execute = type.GetMethod(nameof(TemplateMethod<object, object>.Execute));

        Assert.True(type.IsAbstract);
        Assert.NotNull(execute);
        Assert.False(execute.IsVirtual);
    }

    /// <summary>
    /// Verifies that null is rejected before any step and does not disable a later valid call.
    /// </summary>
    [Fact]
    public void Execute_ThrowsArgumentNullException_WhenInputIsNull()
    {
        var template = new RecordingTemplate<object, object>(input => input);

        Assert.Throws<ArgumentNullException>("input", () => template.Execute(null!));

        Assert.Empty(template.Steps);
        Assert.Empty(template.Inputs);
        Assert.Empty(template.Completions);
        var input = new object();
        Assert.Same(input, template.Execute(input));
    }

    /// <summary>
    /// Verifies synchronous, once-per-step execution with the original input and core result.
    /// </summary>
    [Fact]
    public void Execute_InvokesStepsInOrder_WithOriginalInputAndResult()
    {
        var input = new object();
        var expected = new object();
        var template = new RecordingTemplate<object, object>(_ => expected);

        var actual = template.Execute(input);

        Assert.Equal(new[] { "before", "core", "after" }, template.Steps);
        Assert.Equal(3, template.Inputs.Count);
        Assert.All(template.Inputs, value => Assert.Same(input, value));
        var completion = Assert.Single(template.Completions);
        Assert.Same(input, completion.Input);
        Assert.Same(expected, completion.Result);
        Assert.Same(expected, actual);
    }

    /// <summary>
    /// Verifies that implementing only the core step is sufficient and string validation is domain-specific.
    /// </summary>
    /// <param name="input">A valid non-null string, including empty and whitespace-only strings.</param>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("content")]
    public void Execute_UsesNoOpDefaultHooks_AndAcceptsNonNullStrings(string input)
    {
        TemplateMethod<string, string> template = new IdentityTemplate<string>();

        Assert.Same(input, template.Execute(input));
    }

    /// <summary>
    /// Verifies that value-type inputs, including their default value, are forwarded without extra validation.
    /// </summary>
    /// <param name="input">The input value to return unchanged.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void Execute_SupportsValueTypeInputsAndResults(int input)
    {
        var template = new IdentityTemplate<int>();

        Assert.Equal(input, template.Execute(input));
    }

    /// <summary>
    /// Verifies that a before hook can prepare mutable input while the after hook retains its default behavior.
    /// </summary>
    [Fact]
    public void Execute_BeforeHookChanges_AreVisibleToCoreStep()
    {
        var input = new MutableValue { Value = 4 };
        var template = new PreparingTemplate();

        Assert.Equal(5, template.Execute(input));
        Assert.Equal(5, input.Value);
    }

    /// <summary>
    /// Verifies that the after hook sees the core result before it is returned, without requiring a before hook.
    /// </summary>
    [Fact]
    public void Execute_AfterHookChanges_AreVisibleToCaller()
    {
        var input = new MutableValue { Value = 4 };
        var template = new CompletingTemplate();

        Assert.Same(input, template.Execute(input));
        Assert.Equal(5, input.Value);
    }

    /// <summary>
    /// Verifies that nullable results are passed to the success hook and returned without replacement.
    /// </summary>
    [Fact]
    public void Execute_AllowsNullResult_WhenResultTypeIsNullable()
    {
        var template = new RecordingTemplate<string, string?>(_ => null);

        Assert.Null(template.Execute("input"));

        Assert.Null(Assert.Single(template.Completions).Result);
        Assert.Equal(new[] { "before", "core", "after" }, template.Steps);
    }

    /// <summary>
    /// Verifies that every failing step stops later steps, preserves exception identity and permits a later retry.
    /// </summary>
    /// <param name="failingStep">The step that throws.</param>
    /// <param name="expectedStepCount">The number of steps reached before execution stops.</param>
    [Theory]
    [InlineData("before", 1)]
    [InlineData("core", 2)]
    [InlineData("after", 3)]
    public void Execute_PropagatesOriginalException_StopsLaterSteps_AndAllowsRetry(
        string failingStep, int expectedStepCount)
    {
        var expected = new InvalidOperationException("Step failed.");
        var fail = true;
        var template = new RecordingTemplate<string, string>(input =>
        {
            if (fail && failingStep == "core")
            {
                throw expected;
            }

            return input;
        })
        {
            Before = _ =>
            {
                if (fail && failingStep == "before")
                {
                    throw expected;
                }
            },
            After = (_, _) =>
            {
                if (fail && failingStep == "after")
                {
                    throw expected;
                }
            },
        };
        var steps = new[] { "before", "core", "after" };

        var actual = Assert.Throws<InvalidOperationException>(() => template.Execute("first"));

        Assert.Same(expected, actual);
        Assert.Equal(steps.Take(expectedStepCount), template.Steps);
        Assert.Equal(failingStep == "after" ? 1 : 0, template.Completions.Count);

        fail = false;
        template.Steps.Clear();

        Assert.Equal("retry", template.Execute("retry"));
        Assert.Equal(steps, template.Steps);
    }

    /// <summary>
    /// Verifies that failed execution does not roll back effects already made by an earlier hook.
    /// </summary>
    [Fact]
    public void Execute_DoesNotRollBackPartialEffects_WhenCoreFails()
    {
        var input = new MutableValue();
        var expected = new InvalidOperationException("Core failed.");
        var template = new RecordingTemplate<MutableValue, int>(_ => throw expected)
        {
            Before = value => value.Value++,
        };

        var actual = Assert.Throws<InvalidOperationException>(() => template.Execute(input));

        Assert.Same(expected, actual);
        Assert.Equal(1, input.Value);
        Assert.Empty(template.Completions);
    }

    /// <summary>
    /// Verifies that repeated calls execute all steps afresh rather than caching a result or becoming one-shot.
    /// </summary>
    [Fact]
    public void Execute_RunsEntireAlgorithm_ForEveryCall()
    {
        var template = new RecordingTemplate<string, object>(_ => new object());

        var first = template.Execute("first");
        var second = template.Execute("second");
        var third = template.Execute("first");

        Assert.NotSame(first, second);
        Assert.NotSame(first, third);
        Assert.Equal(3, template.Completions.Count);
        Assert.Equal(Enumerable.Repeat(new[] { "before", "core", "after" }, 3).SelectMany(steps => steps),
            template.Steps);
        Assert.Equal(["first", "second", "first"], template.Completions.Select(call => call.Input));
    }

    /// <summary>
    /// Verifies that safe nested execution runs immediately with separate call-local inputs and results.
    /// </summary>
    [Fact]
    public void Execute_SupportsNestedCalls_InCallStackOrder()
    {
        var template = new RecordingTemplate<string, string>(input => input);
        var order = new List<string>();
        template.Before = input =>
        {
            order.Add($"before:{input}");
            if (input == "outer")
            {
                Assert.Equal("inner", template.Execute("inner"));
            }
        };
        template.After = (input, result) => order.Add($"after:{input}:{result}");

        Assert.Equal("outer", template.Execute("outer"));

        Assert.Equal(new[] { "before:outer", "before:inner", "after:inner:inner", "after:outer:outer" }, order);
        Assert.Equal(new[] { "before", "before", "core", "after", "core", "after" }, template.Steps);
        Assert.Equal(["inner", "outer"], template.Completions.Select(call => call.Result));
    }

    private sealed class IdentityTemplate<T> : TemplateMethod<T, T> where T : notnull
    {
        protected override T ExecuteCore(T input)
        {
            return input;
        }
    }

    private sealed class MutableValue
    {
        public int Value { get; set; }
    }

    private sealed class PreparingTemplate : TemplateMethod<MutableValue, int>
    {
        protected override void OnExecuting(MutableValue input)
        {
            input.Value++;
        }

        protected override int ExecuteCore(MutableValue input)
        {
            return input.Value;
        }
    }

    private sealed class CompletingTemplate : TemplateMethod<MutableValue, MutableValue>
    {
        protected override MutableValue ExecuteCore(MutableValue input)
        {
            return input;
        }

        protected override void OnExecuted(MutableValue input, MutableValue result)
        {
            result.Value++;
        }
    }

    private sealed class RecordingTemplate<TInput, TResult> : TemplateMethod<TInput, TResult> where TInput : notnull
    {
        private readonly Func<TInput, TResult> _operation;

        public RecordingTemplate(Func<TInput, TResult> operation)
        {
            _operation = operation;
        }

        public List<string> Steps { get; } = [];

        public List<TInput> Inputs { get; } = [];

        public List<(TInput Input, TResult Result)> Completions { get; } = [];

        public Action<TInput>? Before { get; set; }

        public Action<TInput, TResult>? After { get; set; }

        protected override void OnExecuting(TInput input)
        {
            Steps.Add("before");
            Inputs.Add(input);
            Before?.Invoke(input);
        }

        protected override TResult ExecuteCore(TInput input)
        {
            Steps.Add("core");
            Inputs.Add(input);
            return _operation(input);
        }

        protected override void OnExecuted(TInput input, TResult result)
        {
            Steps.Add("after");
            Inputs.Add(input);
            Completions.Add((input, result));
            After?.Invoke(input, result);
        }
    }
}
