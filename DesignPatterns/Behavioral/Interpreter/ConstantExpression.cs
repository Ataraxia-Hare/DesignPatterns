namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A terminal expression that returns the same literal value for every interpretation, independently of context.
    /// </summary>
    /// <remarks>
    /// The value is stored as supplied, not copied or disposed. A reference-type value is shared with the caller,
    /// so this expression does not make the referenced object immutable. Null values are accepted when
    /// <typeparamref name="TResult"/> allows them, and interpretation accepts any context, including null.
    /// </remarks>
    /// <typeparam name="TContext">The context type used by the language. Constants do not inspect the context.</typeparam>
    /// <typeparam name="TResult">The type of the literal value.</typeparam>
    public sealed class ConstantExpression<TContext, TResult> : IExpression<TContext, TResult>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ConstantExpression{TContext, TResult}"/> class with a literal.
        /// </summary>
        /// <param name="value">The value returned by every interpretation.</param>
        public ConstantExpression(TResult value)
        {
            Value = value;
        }

        /// <summary>
        /// Gets the literal value supplied to the constructor.
        /// </summary>
        public TResult Value { get; }

        /// <inheritdoc />
        public TResult Interpret(TContext context)
        {
            return Value;
        }
    }
}
