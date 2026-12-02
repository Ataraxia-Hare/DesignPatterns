using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A context for the Strategy pattern that delegates each execution to a caller-selected algorithm. The
    /// strategy can be replaced at run time without recreating the context.
    /// </summary>
    /// <remarks>
    /// The context retains the exact strategy instance supplied by the caller; it never copies, owns or disposes
    /// strategies. Constructing the context or replacing its strategy does not execute an algorithm.
    /// <para>
    /// Each execution invokes the selected strategy once and returns its result without caching. Inputs and results
    /// are passed through unchanged, including null values when supported by the strategy. Exceptions propagate
    /// unchanged and do not reset the selected strategy or roll back its side effects.
    /// </para>
    /// <para>
    /// This class is not thread-safe. A strategy may replace <see cref="Strategy"/> during execution; the current
    /// call completes on the original instance and subsequent calls use the replacement.
    /// </para>
    /// </remarks>
    /// <typeparam name="TInput">The input type accepted by all strategies used by this context.</typeparam>
    /// <typeparam name="TResult">The result type produced by all strategies used by this context.</typeparam>
    public sealed class StrategyContext<TInput, TResult>
    {
        private IStrategy<TInput, TResult> _strategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="StrategyContext{TInput, TResult}"/> class with an initial
        /// strategy, without executing it.
        /// </summary>
        /// <param name="strategy">The algorithm to use until another strategy is selected.</param>
        /// <exception cref="ArgumentNullException"><paramref name="strategy"/> is <see langword="null"/>.</exception>
        public StrategyContext(IStrategy<TInput, TResult> strategy)
        {
            _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        }

        /// <summary>
        /// Gets or sets the algorithm used for subsequent executions. Assigning null throws without changing the
        /// current strategy. Assigning the current instance is allowed and does not execute it.
        /// </summary>
        /// <exception cref="ArgumentNullException">The assigned value is <see langword="null"/>.</exception>
        public IStrategy<TInput, TResult> Strategy
        {
            get { return _strategy; }
            set { _strategy = value ?? throw new ArgumentNullException(nameof(value)); }
        }

        /// <summary>
        /// Executes the currently selected strategy once with the supplied input.
        /// </summary>
        /// <param name="input">The input passed directly to the selected strategy.</param>
        /// <returns>The result returned by the selected strategy.</returns>
        public TResult Execute(TInput input)
        {
            return _strategy.Execute(input);
        }
    }
}
