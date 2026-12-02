using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A base class for a Visitor element that validates visitors before dispatching to a concrete element's hook.
    /// </summary>
    /// <remarks>
    /// Derived concrete elements implement <see cref="OnAccept"/> by calling the visitor's matching
    /// <c>Visit(this)</c> overload. Keep that call in the concrete element, where the compile-time type of
    /// <see langword="this"/> selects its operation, rather than in a shared element base class.
    /// <para>
    /// Acceptance is synchronous and passes the original visitor without retaining, copying, owning or disposing it.
    /// This class does not traverse collections or children; the client, element or visitor chooses traversal order.
    /// Visitors can keep results in their own state, allowing the same elements to support independent operations.
    /// </para>
    /// <para>
    /// Exceptions propagate unchanged and partial effects are not rolled back. This class holds no mutable state
    /// and imposes no restrictions on repeated or nested visits. Thread safety and reentrancy depend on the concrete
    /// elements and visitors.
    /// </para>
    /// </remarks>
    /// <typeparam name="TVisitor">The reference type of the domain visitor interface accepted by this element.</typeparam>
    public abstract class Visitable<TVisitor> : IVisitable<TVisitor> where TVisitor : class
    {
        /// <summary>
        /// Validates the visitor, then calls <see cref="OnAccept"/> once to dispatch the operation.
        /// </summary>
        /// <param name="visitor">The visitor that performs the operation.</param>
        /// <exception cref="ArgumentNullException"><paramref name="visitor"/> is <see langword="null"/>.</exception>
        public void Accept(TVisitor visitor)
        {
            var validVisitor = visitor ?? throw new ArgumentNullException(nameof(visitor));

            OnAccept(validVisitor);
        }

        /// <summary>
        /// Invokes the visitor's operation for the concrete element type.
        /// </summary>
        /// <param name="visitor">The original, non-null visitor supplied to <see cref="Accept"/>.</param>
        protected abstract void OnAccept(TVisitor visitor);
    }
}
