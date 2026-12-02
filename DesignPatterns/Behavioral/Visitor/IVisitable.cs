namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Defines an element that accepts a visitor and dispatches to the operation for its concrete type.
    /// </summary>
    /// <remarks>
    /// Use a domain visitor interface as <typeparamref name="TVisitor"/> so clients can visit different element
    /// types through the same acceptance contract. The element selects the correctly typed operation; the concrete
    /// visitor supplies its behavior. This contract does not prescribe traversal of child elements.
    /// </remarks>
    /// <typeparam name="TVisitor">The reference type of the visitor accepted by the element.</typeparam>
    public interface IVisitable<in TVisitor> where TVisitor : class
    {
        /// <summary>
        /// Invokes the supplied visitor's operation for this element.
        /// </summary>
        /// <param name="visitor">The visitor that performs the operation.</param>
        /// <exception cref="System.ArgumentNullException"><paramref name="visitor"/> is <see langword="null"/>.</exception>
        void Accept(TVisitor visitor);
    }
}
