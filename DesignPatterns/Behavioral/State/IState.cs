using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Represents behavior that depends on the current state of a context.
    /// </summary>
    /// <remarks>
    /// A concrete state can change behavior for later requests by asking the supplied context to transition to
    /// another state. States need not retain the context and can be shared when their implementation permits it.
    /// </remarks>
    /// <typeparam name="TContext">The context type whose operations and transition methods are used by the state.</typeparam>
    public interface IState<in TContext> where TContext : class
    {
        /// <summary>
        /// Handles one synchronous request for the supplied context.
        /// </summary>
        /// <param name="context">The context making the request.</param>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
        void Handle(TContext context);
    }
}
