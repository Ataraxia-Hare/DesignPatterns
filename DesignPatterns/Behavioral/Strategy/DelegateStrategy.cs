using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Adapts a delegate to the Strategy contract so that a small algorithm can be supplied without defining a
    /// separate strategy class.
    /// </summary>
    /// <remarks>
    /// Construction stores the delegate without invoking it. Each execution invokes the same delegate once, passing
    /// the input and result through unchanged without caching. Exceptions propagate unchanged.
    /// The delegate's captured state, validation and thread safety remain the caller's responsibility.
    /// </remarks>
    /// <typeparam name="TInput">The input type accepted by the algorithm.</typeparam>
    /// <typeparam name="TResult">The result type produced by the algorithm.</typeparam>
    public sealed class DelegateStrategy<TInput, TResult> : IStrategy<TInput, TResult>
    {
        private readonly Func<TInput, TResult> _algorithm;

        /// <summary>
        /// Initializes a new instance of the <see cref="DelegateStrategy{TInput, TResult}"/> class with an algorithm,
        /// without executing it.
        /// </summary>
        /// <param name="algorithm">The delegate to invoke for each execution.</param>
        /// <exception cref="ArgumentNullException"><paramref name="algorithm"/> is <see langword="null"/>.</exception>
        public DelegateStrategy(Func<TInput, TResult> algorithm)
        {
            _algorithm = algorithm ?? throw new ArgumentNullException(nameof(algorithm));
        }

        /// <inheritdoc />
        public TResult Execute(TInput input)
        {
            return _algorithm(input);
        }
    }
}
