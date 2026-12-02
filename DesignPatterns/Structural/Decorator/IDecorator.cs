namespace DesignPatterns.Structural
{
    /// <summary>
    /// Exposes the component that a decorator wraps, so that code can look through a stack of decorators to the
    /// component at the bottom of it. <see cref="Decorator{TComponent}"/> implements this interface; implement it
    /// directly in a decorator that cannot derive from that class, for example because the component type is an
    /// abstract class that the decorator has to derive from itself.
    /// </summary>
    /// <remarks>
    /// <see cref="Decorator{TComponent}.Unwrap"/> and <see cref="Decorator{TComponent}.GetLayers"/> follow this
    /// interface from a decorated component down to the first component that does not implement it, which is the
    /// bottom of the stack. A decorator that does not implement this interface is therefore treated as a component.
    /// <para>
    /// An implementation must return the same component on every call and never <see langword="null"/>. It must not
    /// make a stack contain itself, directly or indirectly, because the members that walk a stack would never finish.
    /// </para>
    /// </remarks>
    /// <typeparam name="TComponent">
    /// The type of the component that the decorator wraps. It is typically the interface or abstract class that the
    /// components and the decorators share. The interface is covariant, so a decorator of a derived component type
    /// can be inspected as a decorator of one of its base types.
    /// </typeparam>
    public interface IDecorator<out TComponent> where TComponent : class
    {
        /// <summary>
        /// Gets the component that this decorator wraps. It is never <see langword="null"/>.
        /// </summary>
        TComponent Component { get; }
    }
}
