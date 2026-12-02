using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A base class for the State pattern that validates a context before delegating a request to concrete behavior.
    /// </summary>
    /// <remarks>
    /// The original context is passed synchronously to <see cref="OnHandle"/> once per valid request. This class
    /// does not retain, copy, own or dispose the context. A state can instead implement <see cref="IState{TContext}"/>
    /// directly, or use a domain-specific state contract with <see cref="StateContext{TState}"/>.
    /// <para>
    /// Exceptions propagate unchanged; partial effects, including transitions already performed by the state, are
    /// not rolled back. This class holds no mutable state. Reuse, reentrancy and thread safety depend on the
    /// concrete state and its context.
    /// </para>
    /// </remarks>
    /// <typeparam name="TContext">The context type whose operations and transition methods are used by the state.</typeparam>
    public abstract class State<TContext> : IState<TContext> where TContext : class
    {
        /// <summary>
        /// Validates the context, then calls <see cref="OnHandle"/> once to handle the request.
        /// </summary>
        /// <param name="context">The context making the request.</param>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
        public void Handle(TContext context)
        {
            var validContext = context ?? throw new ArgumentNullException(nameof(context));
            OnHandle(validContext);
        }

        /// <summary>
        /// Performs behavior for the current state and optionally asks the context to transition to another state.
        /// </summary>
        /// <param name="context">The original, non-null context supplied to <see cref="Handle"/>.</param>
        protected abstract void OnHandle(TContext context);
    }
}
