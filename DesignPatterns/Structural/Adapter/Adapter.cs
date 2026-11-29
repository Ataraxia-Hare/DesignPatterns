using System;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A generic base class for object adapters in the Adapter pattern. An adapter converts the interface of an
    /// existing class, the adaptee, into the interface that clients expect, the target, so that classes with
    /// incompatible interfaces can work together without modifying either of them.
    /// </summary>
    /// <remarks>
    /// Derived classes implement the target interface and fulfil each of its members by delegating to
    /// <see cref="Adaptee"/>, converting arguments, results and errors on the way. Clients depend only on the target
    /// interface, so an adapter can be used wherever a native implementation of the target is expected, and the adaptee
    /// does not need to know that it is being adapted.
    /// <para>
    /// The adapter wraps the instance that is passed to the constructor and does not copy it: changes made to the
    /// adaptee are immediately visible through the adapter, and several adapters, possibly for different targets, can
    /// wrap the same adaptee. The adapter never takes ownership of the adaptee and never disposes it, so the lifetime
    /// of the adaptee stays the responsibility of the caller.
    /// </para>
    /// <para>
    /// This class holds no mutable state, so reading <see cref="Adaptee"/> from multiple threads is safe. Whether the
    /// operations of a derived class are thread-safe depends only on the derived class and the adaptee; the adapter
    /// does not add any synchronization of its own.
    /// </para>
    /// <para>
    /// This class supports the object adapter, which holds the adaptee by composition. It therefore adapts every
    /// subclass of <typeparamref name="TAdaptee"/> and keeps the members of the adaptee out of the interface that
    /// clients see. The class adapter, which derives from the adaptee and implements the target interface at the same
    /// time, and the two-way adapter, which implements the interfaces of both sides, need no support from this class.
    /// Use <see cref="AdapterRegistry{TTarget}"/> to choose the adapter for an object at run time, based on the type
    /// of the adaptee.
    /// </para>
    /// </remarks>
    /// <typeparam name="TAdaptee">
    /// The type of the adaptee, the existing class or interface whose interface is adapted. An adapter can only use the
    /// members that <typeparamref name="TAdaptee"/> declares, so specifying a base class or an interface lets the same
    /// adapter wrap every type derived from it.
    /// </typeparam>
    public abstract class Adapter<TAdaptee> where TAdaptee : class
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Adapter{TAdaptee}"/> class that adapts the specified adaptee.
        /// </summary>
        /// <param name="adaptee">The adaptee whose interface is adapted. It is wrapped as is and not copied.</param>
        /// <exception cref="ArgumentNullException"><paramref name="adaptee"/> is <see langword="null"/>.</exception>
        protected Adapter(TAdaptee adaptee)
        {
            Adaptee = adaptee ?? throw new ArgumentNullException(nameof(adaptee));
        }

        /// <summary>
        /// Gets the adaptee that this adapter delegates to. It is never <see langword="null"/> and does not change
        /// during the lifetime of the instance.
        /// </summary>
        protected TAdaptee Adaptee { get; }
    }
}
