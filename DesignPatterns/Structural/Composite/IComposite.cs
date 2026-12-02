using System.Collections.Generic;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// Defines a component of a part-whole hierarchy that is made up of other components, as opposed to a leaf, which
    /// is not.
    /// </summary>
    /// <remarks>
    /// The Composite pattern lets clients treat individual objects and groups of objects uniformly: a client works
    /// with <typeparamref name="TComponent"/> and does not need to know whether it holds a leaf or a composite. A
    /// component is a composite if, and only if, it implements this interface. Code that does need the structure can
    /// therefore discover it with a type check, while leaves are not forced to carry child management members that they
    /// cannot support.
    /// <para>
    /// Implementations must guarantee that <see cref="Children"/> is never <see langword="null"/> and that the
    /// hierarchy is acyclic: a composite must not contain itself, directly or indirectly.
    /// <see cref="Composite{TComponent}"/> checks for cycles before attaching a child. A custom implementation must
    /// preserve this invariant if it later changes its own children.
    /// </para>
    /// </remarks>
    /// <typeparam name="TComponent">
    /// The type of the components that make up the hierarchy. It is usually an interface that both the leaves and the
    /// composites implement. The type parameter is covariant, so a composite of a more derived component type can be
    /// used where a composite of a more general one is expected.
    /// </typeparam>
    public interface IComposite<out TComponent>
        where TComponent : class
    {
        /// <summary>
        /// Gets the components that this composite is made up of, in order.
        /// </summary>
        /// <value>
        /// The children of this composite. It is empty if there are none, and never <see langword="null"/>.
        /// </value>
        IReadOnlyList<TComponent> Children { get; }
    }
}
