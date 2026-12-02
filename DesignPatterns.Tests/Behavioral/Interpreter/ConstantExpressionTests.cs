using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for the literal terminal expression and its context-independent interpretation.
/// </summary>
public class ConstantExpressionTests
{
    /// <summary>
    /// Verifies that a literal retains its value and returns it on every interpretation.
    /// </summary>
    /// <param name="value">The literal value.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(-7)]
    [InlineData(int.MaxValue)]
    public void Interpret_ReturnsStoredValue_ForEveryContext(int value)
    {
        var expression = new ConstantExpression<object, int>(value);

        Assert.Equal(value, expression.Value);
        Assert.Equal(value, expression.Interpret(new object()));
        Assert.Equal(value, expression.Interpret(new object()));
        Assert.Equal(value, expression.Interpret(null!));
    }

    /// <summary>
    /// Verifies that reference-type literals are shared rather than cloned or frozen.
    /// </summary>
    [Fact]
    public void Interpret_ReturnsOriginalReference_AndReflectsChangesToTheValue()
    {
        var value = new List<string> { "first" };
        var expression = new ConstantExpression<object, List<string>>(value);

        Assert.Same(value, expression.Value);
        Assert.Same(value, expression.Interpret(new object()));

        value.Add("second");

        Assert.Same(value, expression.Interpret(new object()));
        Assert.Equal(new[] { "first", "second" }, expression.Value);
    }

    /// <summary>
    /// Verifies that a null literal is a valid result rather than an invalid operand.
    /// </summary>
    [Fact]
    public void Interpret_AcceptsNullLiteral_AndNullableContext()
    {
        IExpression<object?, string?> expression = new ConstantExpression<object?, string?>(null);

        Assert.Null(expression.Interpret(null));
        Assert.Null(expression.Interpret(new object()));
    }

    /// <summary>
    /// Verifies that nullable value-type literals can also represent no value.
    /// </summary>
    [Fact]
    public void Interpret_AcceptsNullableValueTypeResult()
    {
        var expression = new ConstantExpression<int, int?>(null);

        Assert.Null(expression.Value);
        Assert.Null(expression.Interpret(42));
    }

    /// <summary>
    /// Verifies that value-type contexts and results need no reference-type constraints.
    /// </summary>
    [Fact]
    public void Interpret_AcceptsValueTypeContext()
    {
        IExpression<int, bool> expression = new ConstantExpression<int, bool>(true);

        Assert.True(expression.Interpret(0));
        Assert.True(expression.Interpret(123));
    }

    /// <summary>
    /// Verifies contravariant contexts and covariant results through the expression contract.
    /// </summary>
    [Fact]
    public void IExpression_SupportsContextContravariance_AndResultCovariance()
    {
        IExpression<object, string> original = new ConstantExpression<object, string>("literal");
        IExpression<string, object> adapted = original;

        Assert.Same(original, adapted);
        Assert.Equal("literal", adapted.Interpret("context"));
    }
}
