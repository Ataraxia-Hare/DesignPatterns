namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Defines an operation on one concrete element type in the Visitor pattern.
    /// </summary>
    /// <remarks>
    /// A domain visitor interface combines this contract for each supported concrete element type. Each element
    /// calls the matching <see cref="Visit"/> overload from its acceptance method, providing double dispatch without
    /// runtime type tests. New operations implement the domain visitor interface without changing the elements.
    /// Adding an element type requires extending that interface and its visitors.
    /// <para>
    /// Visits are synchronous. Result storage, element mutation, traversal and thread safety belong to concrete
    /// implementations. Exceptions propagate to the caller.
    /// </para>
    /// </remarks>
    /// <typeparam name="TElement">The reference type of the element handled by this operation.</typeparam>
    public interface IVisitor<in TElement> where TElement : class
    {
        /// <summary>
        /// Performs the operation on the specified element.
        /// </summary>
        /// <param name="element">The non-null element being visited.</param>
        /// <exception cref="System.ArgumentNullException"><paramref name="element"/> is <see langword="null"/>.</exception>
        void Visit(TElement element);
    }
}
