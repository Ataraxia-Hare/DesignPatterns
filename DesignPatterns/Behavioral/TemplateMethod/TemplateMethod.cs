using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A generic base class for the Template Method pattern that fixes the execution order while letting derived
    /// classes implement the core operation and optionally customize the steps before and after it.
    /// </summary>
    /// <remarks>
    /// <see cref="Execute"/> is not virtual: every call validates its input, calls <see cref="OnExecuting"/>,
    /// calls <see cref="ExecuteCore"/>, and calls <see cref="OnExecuted"/> before returning the core result.
    /// The optional hooks do nothing by default. Construction does not invoke any steps.
    /// <para>
    /// All steps run synchronously. An exception from any step propagates unchanged and prevents later steps from
    /// running. In particular, <see cref="OnExecuted"/> is a success hook, not a cleanup hook, and an exception from it
    /// prevents the result from being returned. Partial effects are not rolled back; derived classes must manage
    /// resource cleanup within their own steps.
    /// </para>
    /// <para>
    /// Input and result values are passed as supplied, without copying, caching, ownership or disposal. Results may
    /// be nullable when <typeparamref name="TResult"/> allows it. This class holds no mutable state and imposes no
    /// one-shot or reentrancy restriction; repeatability, thread safety and safe nested execution depend on the
    /// derived class and the objects it uses.
    /// </para>
    /// </remarks>
    /// <typeparam name="TInput">The non-null input type shared by all steps.</typeparam>
    /// <typeparam name="TResult">The result type produced by the core operation.</typeparam>
    public abstract class TemplateMethod<TInput, TResult> where TInput : notnull
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TemplateMethod{TInput, TResult}"/> class without executing it.
        /// </summary>
        protected TemplateMethod()
        {
        }

        /// <summary>
        /// Runs the before hook, core operation and success hook in that order, then returns the core result.
        /// </summary>
        /// <param name="input">The non-null input passed to every step.</param>
        /// <returns>The exact result returned by <see cref="ExecuteCore"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="input"/> is <see langword="null"/>.</exception>
        public TResult Execute(TInput input)
        {
            var validInput = input ?? throw new ArgumentNullException(nameof(input));

            OnExecuting(validInput);
            var result = ExecuteCore(validInput);
            OnExecuted(validInput, result);
            return result;
        }

        /// <summary>
        /// Customizes preparation or domain validation before the core operation. The default implementation does nothing.
        /// </summary>
        /// <param name="input">The original, non-null input supplied to <see cref="Execute"/>.</param>
        protected virtual void OnExecuting(TInput input)
        {
        }

        /// <summary>
        /// Performs the required, algorithm-specific operation after the before hook succeeds.
        /// </summary>
        /// <param name="input">The original, non-null input supplied to <see cref="Execute"/>.</param>
        /// <returns>The result passed to the success hook and returned to the caller.</returns>
        protected abstract TResult ExecuteCore(TInput input);

        /// <summary>
        /// Customizes successful completion after the core operation. The default implementation does nothing.
        /// </summary>
        /// <param name="input">The original, non-null input supplied to <see cref="Execute"/>.</param>
        /// <param name="result">The exact result returned by <see cref="ExecuteCore"/>.</param>
        protected virtual void OnExecuted(TInput input, TResult result)
        {
        }
    }
}
