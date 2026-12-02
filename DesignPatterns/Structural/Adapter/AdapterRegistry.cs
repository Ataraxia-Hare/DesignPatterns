using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A thread-safe registry of adapter factories that converts objects of unrelated types into one target type,
    /// choosing the adapter at run time by the type of the object that is being adapted.
    /// </summary>
    /// <remarks>
    /// The registry plays the role of an adapter manager: clients that work with the target type ask it to adapt an
    /// object they received from elsewhere, for example a component of a third-party library or an element of a
    /// heterogeneous collection, without knowing which adapter is used. Supporting one more type of adaptee needs only
    /// one more registration; neither the clients nor the registry change.
    /// <para>
    /// The adapter factory is chosen by the run-time type of the object that is passed to <see cref="Adapt"/> or
    /// <see cref="TryAdapt"/>. A factory registered for a base class or an interface also applies to the types derived
    /// from it, so a subclass or a proxy of a registered type needs no registration of its own. The rules are applied
    /// in this order, and the first one that finds a registration decides:
    /// </para>
    /// <list type="number">
    /// <item>
    /// <description>
    /// The class hierarchy of the object is searched from its own class up to, but excluding,
    /// <see cref="object"/>. The most derived registered class wins.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// The interfaces that the object implements are searched. If registrations exist for interfaces that derive from
    /// each other, the most derived interface wins. If they exist for several unrelated interfaces, the choice is
    /// ambiguous and an <see cref="InvalidOperationException"/> is thrown.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// A registration for <see cref="object"/> serves as the fallback for every object that no other registration
    /// applies to.
    /// </description>
    /// </item>
    /// </list>
    /// <para>
    /// Only the type hierarchy of the object is searched; variance is not taken into account. Every call invokes the
    /// registered factory to create a new adapter and the registry never caches one, so each adapter wraps the object
    /// it was created for. Looking up a registered class needs no allocation; only the search for interface
    /// registrations inspects the interfaces of the type. An object that already implements the target type needs no
    /// adapter class: registering an identity factory for the target type itself, for example
    /// <c>Register&lt;INotifier&gt;(notifier =&gt; notifier)</c>, makes the registry return such objects as they are.
    /// </para>
    /// <para>
    /// All members are thread-safe. Registering or removing a factory is atomic, so a concurrent <see cref="Adapt"/>
    /// either uses the previous factory, the new one or, if the registration is removed, none; a lookup that is already
    /// running may or may not take a concurrent registration into account. Factories are invoked outside of any lock
    /// and must support concurrent calls when the registry is shared between threads, and whether the adapters
    /// themselves are thread-safe depends on the adapters and their adaptees.
    /// </para>
    /// </remarks>
    /// <typeparam name="TTarget">
    /// The target type that all adapters of this registry produce. It is typically an interface that the clients depend
    /// on, so that they never see the types of the adaptees.
    /// </typeparam>
    public sealed class AdapterRegistry<TTarget> where TTarget : class
    {
        private readonly ConcurrentDictionary<Type, Func<object, TTarget>> _adapterFactories =
            new ConcurrentDictionary<Type, Func<object, TTarget>>();

        /// <summary>
        /// Gets the number of registered adapter factories.
        /// </summary>
        public int Count
        {
            get { return _adapterFactories.Count; }
        }

        /// <summary>
        /// Registers the factory that adapts objects of the specified type, replacing the factory that is already
        /// registered for exactly that type, if any.
        /// </summary>
        /// <typeparam name="TAdaptee">
        /// The type of the adaptees that the factory applies to. A class registration also applies to the classes
        /// derived from it, an interface registration to every type that implements it, and a registration for
        /// <see cref="object"/> to every object that nothing else applies to.
        /// </typeparam>
        /// <param name="adapterFactory">
        /// A delegate that wraps an adaptee in a new adapter. It is invoked on every call of <see cref="Adapt"/> or
        /// <see cref="TryAdapt"/> for an object that this registration applies to, and must not return
        /// <see langword="null"/>.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="adapterFactory"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Specify <typeparamref name="TAdaptee"/> explicitly, for example
        /// <c>Register&lt;MailClient&gt;(client =&gt; new MailNotifier(client))</c>, to make clear which type the factory
        /// is registered for.
        /// </remarks>
        public void Register<TAdaptee>(Func<TAdaptee, TTarget> adapterFactory) where TAdaptee : class
        {
            var validAdapterFactory = adapterFactory ?? throw new ArgumentNullException(nameof(adapterFactory));

            _adapterFactories[typeof(TAdaptee)] = adaptee => validAdapterFactory((TAdaptee)adaptee);
        }

        /// <summary>
        /// Removes the factory that is registered for exactly the specified type.
        /// </summary>
        /// <typeparam name="TAdaptee">The type that the factory to remove was registered for.</typeparam>
        /// <returns>
        /// <see langword="true"/> if a factory was registered for <typeparamref name="TAdaptee"/> and has been
        /// removed; otherwise, <see langword="false"/>.
        /// </returns>
        public bool Unregister<TAdaptee>() where TAdaptee : class
        {
            return _adapterFactories.TryRemove(typeof(TAdaptee), out _);
        }

        /// <summary>
        /// Determines whether a factory is registered for exactly the specified type.
        /// </summary>
        /// <typeparam name="TAdaptee">The type to look for.</typeparam>
        /// <returns>
        /// <see langword="true"/> if a factory is registered for <typeparamref name="TAdaptee"/>; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        /// <remarks>
        /// Registrations for base classes and interfaces are not considered, so this method does not tell whether an
        /// object of the type can be adapted; use <see cref="TryAdapt"/> for that. The result can be outdated as soon
        /// as it is returned if other threads register or remove factories.
        /// </remarks>
        public bool IsRegistered<TAdaptee>() where TAdaptee : class
        {
            return _adapterFactories.ContainsKey(typeof(TAdaptee));
        }

        /// <summary>
        /// Adapts the specified object to the target type using the factory that applies to its run-time type.
        /// </summary>
        /// <param name="adaptee">The object to adapt.</param>
        /// <returns>A new adapter that wraps <paramref name="adaptee"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="adaptee"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// No registration applies to the type of <paramref name="adaptee"/>; the choice between the registrations for
        /// several unrelated interfaces that it implements is ambiguous; or the factory returned
        /// <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// Exceptions thrown by the factory are not caught.
        /// </remarks>
        public TTarget Adapt(object adaptee)
        {
            var validAdaptee = adaptee ?? throw new ArgumentNullException(nameof(adaptee));

            var adapterFactory = FindAdapterFactory(validAdaptee.GetType());
            if (adapterFactory == null)
            {
                throw new InvalidOperationException(
                    $"No adapter is registered for objects of type {validAdaptee.GetType()}.");
            }

            return CreateAdapter(adapterFactory, validAdaptee);
        }

        /// <summary>
        /// Adapts the specified object to the target type using the factory that applies to its run-time type, if there
        /// is one.
        /// </summary>
        /// <param name="adaptee">The object to adapt.</param>
        /// <param name="adapter">
        /// When this method returns <see langword="true"/>, contains a new adapter that wraps
        /// <paramref name="adaptee"/>; otherwise, <see langword="null"/>.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if a registration applies to the type of <paramref name="adaptee"/>; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="adaptee"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// The choice between the registrations for several unrelated interfaces that <paramref name="adaptee"/>
        /// implements is ambiguous, or the factory returned <see langword="null"/>. Both are errors in the
        /// registrations rather than a missing registration, so they are reported instead of being treated as
        /// <see langword="false"/>.
        /// </exception>
        /// <remarks>
        /// Unlike <see cref="Adapt"/>, this method does not throw when no registration applies. Exceptions thrown by
        /// the factory are not caught.
        /// </remarks>
        public bool TryAdapt(object adaptee, [NotNullWhen(true)] out TTarget? adapter)
        {
            var validAdaptee = adaptee ?? throw new ArgumentNullException(nameof(adaptee));

            var adapterFactory = FindAdapterFactory(validAdaptee.GetType());
            if (adapterFactory == null)
            {
                adapter = null;
                return false;
            }

            adapter = CreateAdapter(adapterFactory, validAdaptee);
            return true;
        }

        private static TTarget CreateAdapter(Func<object, TTarget> adapterFactory, object adaptee)
        {
            var adapter = adapterFactory(adaptee);
            if (adapter == null)
            {
                throw new InvalidOperationException(
                    $"The adapter factory registered for objects of type {adaptee.GetType()} returned null.");
            }

            return adapter;
        }

        private static bool HasMoreSpecificCandidate(
            Type candidate,
            List<KeyValuePair<Type, Func<object, TTarget>>> candidates)
        {
            foreach (var other in candidates)
            {
                if (other.Key != candidate && candidate.IsAssignableFrom(other.Key))
                {
                    return true;
                }
            }

            return false;
        }

        private Func<object, TTarget>? FindAdapterFactory(Type adapteeType)
        {
            for (var type = adapteeType; type != null && type != typeof(object); type = type.BaseType)
            {
                if (_adapterFactories.TryGetValue(type, out var classFactory))
                {
                    return classFactory;
                }
            }

            var interfaceFactory = FindInterfaceAdapterFactory(adapteeType);
            if (interfaceFactory != null)
            {
                return interfaceFactory;
            }

            return _adapterFactories.TryGetValue(typeof(object), out var fallbackFactory) ? fallbackFactory : null;
        }

        private Func<object, TTarget>? FindInterfaceAdapterFactory(Type adapteeType)
        {
            List<KeyValuePair<Type, Func<object, TTarget>>>? candidates = null;
            foreach (var interfaceType in adapteeType.GetInterfaces())
            {
                if (_adapterFactories.TryGetValue(interfaceType, out var interfaceFactory))
                {
                    candidates ??= new List<KeyValuePair<Type, Func<object, TTarget>>>();
                    candidates.Add(new KeyValuePair<Type, Func<object, TTarget>>(interfaceType, interfaceFactory));
                }
            }

            if (candidates == null)
            {
                return null;
            }

            // An interface is skipped when a registered interface that derives from it exists. The remaining
            // candidates are unrelated to each other, so there must be exactly one.
            KeyValuePair<Type, Func<object, TTarget>>? match = null;
            foreach (var candidate in candidates)
            {
                if (HasMoreSpecificCandidate(candidate.Key, candidates))
                {
                    continue;
                }

                if (match != null)
                {
                    throw new InvalidOperationException(
                        $"Cannot choose an adapter for objects of type {adapteeType}: it implements the unrelated " +
                        $"interfaces {match.Value.Key} and {candidate.Key}, and adapters are registered for both.");
                }

                match = candidate;
            }

            return match?.Value;
        }
    }
}
