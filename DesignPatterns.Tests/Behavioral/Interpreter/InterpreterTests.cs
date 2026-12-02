using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for binary grammar nodes and interpretation of composed, context-dependent expression trees.
/// </summary>
public class InterpreterTests
{
    /// <summary>
    /// Verifies that missing operands are rejected with the correct parameter name.
    /// </summary>
    /// <param name="missingLeft">Whether the left operand is absent.</param>
    /// <param name="missingRight">Whether the right operand is absent.</param>
    /// <param name="parameterName">The first invalid parameter.</param>
    [Theory]
    [InlineData(true, false, "left")]
    [InlineData(false, true, "right")]
    [InlineData(true, true, "left")]
    public void Constructor_ThrowsArgumentNullException_WhenAnOperandIsNull(
        bool missingLeft, bool missingRight, string parameterName)
    {
        var operand = new ConstantExpression<object, int>(1);

        Assert.Throws<ArgumentNullException>(parameterName, () => new SumExpression<object>(
            missingLeft ? null! : operand, missingRight ? null! : operand));
    }

    /// <summary>
    /// Verifies that binding operands never interprets either child.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotInterpretOperands()
    {
        var calls = 0;
        var operand = new CallbackExpression<object, int>(_ => ++calls);

        _ = new SumExpression<object>(operand, operand);

        Assert.Equal(0, calls);
    }

    /// <summary>
    /// Verifies that protected operands retain their exact identities for the lifetime of a node.
    /// </summary>
    [Fact]
    public void Operands_ReturnOriginalInstances_BeforeAndAfterInterpretation()
    {
        var left = new ConstantExpression<object, int>(2);
        var right = new ConstantExpression<object, int>(3);
        var expression = new SumExpression<object>(left, right);

        Assert.Same(left, expression.LeftOperand);
        Assert.Same(right, expression.RightOperand);
        Assert.Equal(5, expression.Interpret(new object()));
        Assert.Same(left, expression.LeftOperand);
        Assert.Same(right, expression.RightOperand);
    }

    /// <summary>
    /// Verifies that distinct operands receive the caller's context in the order chosen by the grammar rule.
    /// </summary>
    [Fact]
    public void Interpret_ForwardsExactContext_ToEachOperandInOrder()
    {
        var context = new object();
        var calls = new List<string>();
        var left = new CallbackExpression<object, int>(actual =>
        {
            Assert.Same(context, actual);
            calls.Add("left");
            return 2;
        });
        var right = new CallbackExpression<object, int>(actual =>
        {
            Assert.Same(context, actual);
            calls.Add("right");
            return 3;
        });
        IExpression<object, int> expression = new SumExpression<object>(left, right);

        Assert.Equal(5, expression.Interpret(context));
        Assert.Equal(new[] { "left", "right" }, calls);
    }

    /// <summary>
    /// Verifies that a shared child is interpreted per occurrence rather than deduplicated or cached.
    /// </summary>
    [Fact]
    public void Interpret_AllowsTheSameExpression_AsBothOperandsAndAcrossParents()
    {
        var calls = 0;
        var shared = new CallbackExpression<int, int>(context =>
        {
            calls++;
            return context;
        });
        var doubled = new SumExpression<int>(shared, shared);
        var expression = new ProductExpression<int>(doubled, shared);

        Assert.Equal(18, expression.Interpret(3));
        Assert.Equal(3, calls);
        Assert.Equal(32, expression.Interpret(4));
        Assert.Equal(6, calls);
    }

    /// <summary>
    /// Verifies that each interpretation reads current bindings without retaining a previous context or result.
    /// </summary>
    [Fact]
    public void Interpret_ReusesNestedTree_WithUpdatedAndIndependentContexts()
    {
        var x = new VariableExpression("x");
        IExpression<IReadOnlyDictionary<string, int>, int> expression =
            new ProductExpression<IReadOnlyDictionary<string, int>>(
                new SumExpression<IReadOnlyDictionary<string, int>>(
                    x, new ConstantExpression<IReadOnlyDictionary<string, int>, int>(2)), x);
        var first = new Dictionary<string, int> { ["x"] = 3 };
        var second = new Dictionary<string, int> { ["x"] = 7 };

        Assert.Equal(15, expression.Interpret(first));
        first["x"] = 5;
        Assert.Equal(35, expression.Interpret(first));
        Assert.Equal(63, expression.Interpret(second));
        Assert.Equal(35, expression.Interpret(first));
        Assert.Equal(5, first["x"]);
        Assert.Equal(7, second["x"]);
    }

    /// <summary>
    /// Verifies that the syntax tree itself defines grouping rather than an implicit operator precedence.
    /// </summary>
    [Fact]
    public void Interpret_RespectsExplicitTreeGrouping()
    {
        var two = new ConstantExpression<int, int>(2);
        var three = new ConstantExpression<int, int>(3);
        var four = new ConstantExpression<int, int>(4);
        var productOfSum = new ProductExpression<int>(new SumExpression<int>(two, three), four);
        var sumOfProduct = new SumExpression<int>(two, new ProductExpression<int>(three, four));

        Assert.Equal(20, productOfSum.Interpret(0));
        Assert.Equal(14, sumOfProduct.Interpret(0));
    }

    /// <summary>
    /// Verifies that missing variable bindings fail explicitly rather than producing a default value.
    /// </summary>
    [Fact]
    public void Interpret_PropagatesMissingVariableError_AndCanBeRetried()
    {
        var context = new Dictionary<string, int>();
        var expression = new SumExpression<IReadOnlyDictionary<string, int>>(
            new VariableExpression("missing"), new ConstantExpression<IReadOnlyDictionary<string, int>, int>(2));

        Assert.Throws<KeyNotFoundException>(() => expression.Interpret(context));

        context["missing"] = 3;
        Assert.Equal(5, expression.Interpret(context));
    }

    /// <summary>
    /// Verifies that child failures propagate unchanged and do not leave the expression unusable.
    /// </summary>
    /// <param name="failOnLeft">Whether the left operand fails rather than the right.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Interpret_PropagatesOriginalException_AndCanBeRetried(bool failOnLeft)
    {
        var expected = new InvalidOperationException("Interpretation failed.");
        var shouldFail = true;
        var calls = new List<string>();
        var left = new CallbackExpression<object, int>(_ =>
        {
            calls.Add("left");
            return shouldFail && failOnLeft ? throw expected : 2;
        });
        var right = new CallbackExpression<object, int>(_ =>
        {
            calls.Add("right");
            return shouldFail && !failOnLeft ? throw expected : 3;
        });
        var expression = new SumExpression<object>(left, right);

        var actual = Assert.Throws<InvalidOperationException>(() => expression.Interpret(new object()));

        Assert.Same(expected, actual);
        Assert.Equal(failOnLeft ? new[] { "left" } : new[] { "left", "right" }, calls);

        shouldFail = false;
        calls.Clear();
        Assert.Equal(5, expression.Interpret(new object()));
        Assert.Equal(new[] { "left", "right" }, calls);
    }

    /// <summary>
    /// Verifies that Boolean nonterminals can skip the right operand when the left determines the result.
    /// </summary>
    /// <param name="useAnd">Whether to interpret conjunction rather than disjunction.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Interpret_SupportsShortCircuiting_WithoutEvaluatingRightOperand(bool useAnd)
    {
        var left = new ConstantExpression<object, bool>(!useAnd);
        var right = new CallbackExpression<object, bool>(_ =>
            throw new InvalidOperationException("The right operand must not be interpreted."));
        IExpression<object, bool> expression = useAnd
            ? new AndExpression<object>(left, right)
            : new OrExpression<object>(left, right);

        Assert.Equal(!useAnd, expression.Interpret(new object()));
    }

    /// <summary>
    /// Verifies that Boolean rules evaluate the right operand exactly once when it is needed.
    /// </summary>
    /// <param name="useAnd">Whether to interpret conjunction rather than disjunction.</param>
    /// <param name="rightValue">The right operand's value.</param>
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void Interpret_EvaluatesRightOperand_WhenRequiredByBooleanRule(bool useAnd, bool rightValue)
    {
        var context = new object();
        var calls = 0;
        var left = new ConstantExpression<object, bool>(useAnd);
        var right = new CallbackExpression<object, bool>(actual =>
        {
            Assert.Same(context, actual);
            calls++;
            return rightValue;
        });
        IExpression<object, bool> expression = useAnd
            ? new AndExpression<object>(left, right)
            : new OrExpression<object>(left, right);

        Assert.Equal(rightValue, expression.Interpret(context));
        Assert.Equal(1, calls);
    }

    /// <summary>
    /// Verifies that the base class leaves null-context policy to concrete expressions.
    /// </summary>
    [Fact]
    public void Interpret_AllowsNullContext_WhenChildrenDoNotNeedIt()
    {
        var expression = new SumExpression<object?>(
            new ConstantExpression<object?, int>(2), new ConstantExpression<object?, int>(3));

        Assert.Equal(5, expression.Interpret(null));
    }

    private sealed class CallbackExpression<TContext, TResult> : IExpression<TContext, TResult>
    {
        private readonly Func<TContext, TResult> _interpret;

        public CallbackExpression(Func<TContext, TResult> interpret)
        {
            _interpret = interpret;
        }

        public TResult Interpret(TContext context)
        {
            return _interpret(context);
        }
    }

    private sealed class SumExpression<TContext> : BinaryExpression<TContext, int>
    {
        public SumExpression(IExpression<TContext, int> left, IExpression<TContext, int> right) : base(left, right)
        {
        }

        public IExpression<TContext, int> LeftOperand
        {
            get { return Left; }
        }

        public IExpression<TContext, int> RightOperand
        {
            get { return Right; }
        }

        public override int Interpret(TContext context)
        {
            return Left.Interpret(context) + Right.Interpret(context);
        }
    }

    private sealed class ProductExpression<TContext> : BinaryExpression<TContext, int>
    {
        public ProductExpression(IExpression<TContext, int> left, IExpression<TContext, int> right) : base(left, right)
        {
        }

        public override int Interpret(TContext context)
        {
            return Left.Interpret(context) * Right.Interpret(context);
        }
    }

    private sealed class VariableExpression : IExpression<IReadOnlyDictionary<string, int>, int>
    {
        private readonly string _name;

        public VariableExpression(string name)
        {
            _name = name;
        }

        public int Interpret(IReadOnlyDictionary<string, int> context)
        {
            return context[_name];
        }
    }

    private sealed class AndExpression<TContext> : BinaryExpression<TContext, bool>
    {
        public AndExpression(IExpression<TContext, bool> left, IExpression<TContext, bool> right) : base(left, right)
        {
        }

        public override bool Interpret(TContext context)
        {
            return Left.Interpret(context) && Right.Interpret(context);
        }
    }

    private sealed class OrExpression<TContext> : BinaryExpression<TContext, bool>
    {
        public OrExpression(IExpression<TContext, bool> left, IExpression<TContext, bool> right) : base(left, right)
        {
        }

        public override bool Interpret(TContext context)
        {
            return Left.Interpret(context) || Right.Interpret(context);
        }
    }
}
