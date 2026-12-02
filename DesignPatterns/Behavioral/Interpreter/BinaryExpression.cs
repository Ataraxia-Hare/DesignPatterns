using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A base class for a nonterminal Interpreter expression whose grammar rule combines two child expressions.
    /// </summary>
    /// <remarks>
    /// Derived classes implement <see cref="Interpret"/> using <see cref="Left"/> and <see cref="Right"/>, for
    /// example by adding their results or applying short-circuit Boolean logic. Construction only binds the children;
    /// it never interprets them. The base class imposes no evaluation order and does not eagerly evaluate operands.
    /// <para>
    /// Children are retained as supplied, never copied, replaced or disposed. An expression can be shared by multiple
    /// parents or used for both operands. Context validation, side effects, result caching and thread safety remain the
    /// responsibility of concrete expressions and their contexts.
    /// </para>
    /// </remarks>
    /// <typeparam name="TContext">The context type shared by the expression and its children.</typeparam>
    /// <typeparam name="TResult">The result type shared by the expression and its children.</typeparam>
    public abstract class BinaryExpression<TContext, TResult> : IExpression<TContext, TResult>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BinaryExpression{TContext, TResult}"/> class with two operands.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="left"/> or <paramref name="right"/> is <see langword="null"/>.
        /// </exception>
        protected BinaryExpression(IExpression<TContext, TResult> left, IExpression<TContext, TResult> right)
        {
            Left = left ?? throw new ArgumentNullException(nameof(left));
            Right = right ?? throw new ArgumentNullException(nameof(right));
        }

        /// <summary>
        /// Gets the exact left operand supplied to the constructor.
        /// </summary>
        protected IExpression<TContext, TResult> Left { get; }

        /// <summary>
        /// Gets the exact right operand supplied to the constructor.
        /// </summary>
        protected IExpression<TContext, TResult> Right { get; }

        /// <inheritdoc />
        public abstract TResult Interpret(TContext context);
    }
}
