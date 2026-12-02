namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Represents an interchangeable algorithm in the Strategy pattern. A context delegates work to this contract
    /// without depending on the concrete algorithm.
    /// </summary>
    /// <remarks>
    /// Concrete strategies define input validation, side effects and result semantics. Execution is synchronous;
    /// this contract does not imply that an algorithm is pure, reusable or thread-safe. Exceptions propagate to
    /// the caller.
    /// </remarks>
    /// <typeparam name="TInput">The input type accepted by the algorithm.</typeparam>
    /// <typeparam name="TResult">The result type produced by the algorithm.</typeparam>
    public interface IStrategy<in TInput, out TResult>
    {
        /// <summary>
        /// Executes this algorithm with the supplied input.
        /// </summary>
        /// <param name="input">
        /// The input for this execution. Whether a null input is accepted depends on the concrete strategy.
        /// </param>
        /// <returns>The result produced by this algorithm.</returns>
        TResult Execute(TInput input);
    }
}
