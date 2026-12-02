using System;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A generic abstraction for the Bridge pattern. It decouples an abstraction from its implementation so that both
    /// can vary independently: the abstraction is a class hierarchy derived from this class, the implementation is a
    /// separate hierarchy of implementor types, and the only link between them is the implementor reference held by
    /// this class and exposed to derived classes through <see cref="Implementor"/>.
    /// </summary>
    /// <remarks>
    /// Derived classes (the refined abstractions) define the operations that clients use and implement them by
    /// delegating the primitive steps to <see cref="Implementor"/>, so they never depend on a concrete implementor.
    /// Because the implementor is supplied by the caller, new abstractions and new implementors can be added
    /// independently and every abstraction can be combined with every implementor, instead of needing one class for
    /// each combination.
    /// <para>
    /// The implementor is set once, in the constructor, and never changes; use
    /// <see cref="SwitchableBridge{TImplementor}"/> when it has to be exchanged at run time. The bridge never takes
    /// ownership of the implementor and never disposes it, so one implementor can be shared by several bridges and its
    /// lifetime stays the responsibility of the caller.
    /// </para>
    /// <para>
    /// This class holds no mutable state, so reading <see cref="Implementor"/> from multiple threads is safe. Whether
    /// the operations of a derived class are thread-safe depends only on the derived class and the implementor.
    /// </para>
    /// </remarks>
    /// <typeparam name="TImplementor">
    /// The type of the implementor. It is typically an interface or an abstract class that declares the primitive
    /// operations the abstraction is built on, so that the abstraction does not depend on concrete implementors.
    /// </typeparam>
    public abstract class Bridge<TImplementor> where TImplementor : class
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Bridge{TImplementor}"/> class that delegates to the specified
        /// implementor.
        /// </summary>
        /// <param name="implementor">The implementor that performs the primitive operations of this abstraction.</param>
        /// <exception cref="ArgumentNullException"><paramref name="implementor"/> is <see langword="null"/>.</exception>
        protected Bridge(TImplementor implementor)
        {
            Implementor = implementor ?? throw new ArgumentNullException(nameof(implementor));
        }

        /// <summary>
        /// Gets the implementor that this abstraction delegates its primitive operations to. It is never
        /// <see langword="null"/> and does not change during the lifetime of the instance.
        /// </summary>
        protected TImplementor Implementor { get; }
    }
}
