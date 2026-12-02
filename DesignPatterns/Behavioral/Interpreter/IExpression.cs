namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Represents an expression in a language's abstract syntax tree. Terminal expressions interpret individual
    /// values, while nonterminal expressions interpret grammar rules in terms of other expressions.
    /// </summary>
    /// <remarks>
    /// The client builds an expression tree and supplies the context for each interpretation. Concrete expressions
    /// define the grammar, context validation and evaluation rules, including operand order and short-circuiting.
    /// This contract does not parse source text, cache results or imply that expressions are pure or thread-safe.
    /// Exceptions from interpretation propagate to the caller.
    /// </remarks>
    /// <typeparam name="TContext">
    /// The context containing information needed during interpretation, such as variable bindings or application state.
    /// </typeparam>
    /// <typeparam name="TResult">The result of interpreting an expression.</typeparam>
    public interface IExpression<in TContext, out TResult>
    {
        /// <summary>
        /// Interprets this expression using the supplied context.
        /// </summary>
        /// <param name="context">
        /// The context for this interpretation. Whether a null context is accepted depends on the concrete expression.
        /// </param>
        /// <returns>The value produced by this expression.</returns>
        TResult Interpret(TContext context);
    }
}
