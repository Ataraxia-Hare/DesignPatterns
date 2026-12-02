using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A base class for a State context that retains a non-null current state and supports explicit transitions.
    /// </summary>
    /// <remarks>
    /// Derived contexts expose domain operations and delegate them to <see cref="CurrentState"/>. The state type
    /// can implement <see cref="IState{TContext}"/> or a domain-specific interface with multiple operations.
    /// A context decides which transitions clients and states can request through its own methods.
    /// <para>
    /// States are stored exactly as supplied and are never copied, owned or disposed. Construction and transitions
    /// do not invoke state behavior or lifecycle callbacks. State instances can be reused or shared when their
    /// implementation permits it; context-specific data should normally remain in the context.
    /// </para>
    /// <para>
    /// A transition takes effect immediately. A handler already running continues on its original state; the next
    /// read of <see cref="CurrentState"/> observes the replacement. Exceptions from derived operations propagate
    /// normally and do not roll back transitions or other partial effects. This class is not thread-safe.
    /// </para>
    /// </remarks>
    /// <typeparam name="TState">The interface or base class defining the context's state-dependent behavior.</typeparam>
    public abstract class StateContext<TState> where TState : class
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="StateContext{TState}"/> class without invoking state behavior.
        /// </summary>
        /// <param name="initialState">The state used until the first transition.</param>
        /// <exception cref="ArgumentNullException"><paramref name="initialState"/> is <see langword="null"/>.</exception>
        protected StateContext(TState initialState)
        {
            CurrentState = initialState ?? throw new ArgumentNullException(nameof(initialState));
        }

        /// <summary>
        /// Gets the exact current state instance, which is never <see langword="null"/>.
        /// </summary>
        protected TState CurrentState { get; private set; }

        /// <summary>
        /// Immediately replaces the current state without executing either state.
        /// </summary>
        /// <param name="state">The state used for subsequent state-dependent operations.</param>
        /// <exception cref="ArgumentNullException"><paramref name="state"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Passing the current state is allowed. A null state is rejected before changing <see cref="CurrentState"/>.
        /// This method does not validate domain-specific transition rules; derived contexts or concrete states do so.
        /// </remarks>
        protected void ChangeState(TState state)
        {
            CurrentState = state ?? throw new ArgumentNullException(nameof(state));
        }
    }
}
