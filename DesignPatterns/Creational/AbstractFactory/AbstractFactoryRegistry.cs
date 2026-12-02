using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace DesignPatterns.Creational
{
    /// <summary>
    /// A thread-safe registry that selects a concrete factory at runtime by key.
    /// </summary>
    /// <typeparam name="TKey">
    /// The type of the keys that identify the registered factories, for example a name read from a configuration file or
    /// an enumeration.
    /// </typeparam>
    /// <typeparam name="TFactory">
    /// The type of the registered factories. It is usually <see cref="AbstractFactory"/> or an application-specific
    /// abstract factory interface that exposes the products of one family.
    /// </typeparam>
    /// <remarks>
    /// Every registered factory produces one product family. The registry lets client code pick the family from a key
    /// that is only known at runtime without referencing any concrete factory type.
    /// <para>
    /// All members can be called concurrently. A factory is registered either as an existing instance or as a creator
    /// delegate. A creator is not invoked during registration; it runs on the first request for its key and at most once.
    /// Concurrent requests wait for that single invocation and share the factory it returned. Like
    /// <see cref="Lazy{T}"/>, the registry caches a failure of the creator and rethrows it on every later request for
    /// that key, and a request for the same key from inside its own creator throws
    /// <see cref="InvalidOperationException"/>.
    /// </para>
    /// </remarks>
    public sealed class AbstractFactoryRegistry<TKey, TFactory>
        where TKey : notnull
        where TFactory : class
    {
        private readonly ConcurrentDictionary<TKey, Lazy<TFactory>> _factories;

        /// <summary>
        /// Initializes a new instance of the <see cref="AbstractFactoryRegistry{TKey, TFactory}"/> class that compares
        /// keys with the default equality comparer of <typeparamref name="TKey"/>.
        /// </summary>
        public AbstractFactoryRegistry()
            : this(null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AbstractFactoryRegistry{TKey, TFactory}"/> class that compares
        /// keys with the specified comparer.
        /// </summary>
        /// <param name="comparer">
        /// The comparer to use for the keys, for example <see cref="StringComparer.OrdinalIgnoreCase"/>, or
        /// <see langword="null"/> to use the default equality comparer of <typeparamref name="TKey"/>.
        /// </param>
        public AbstractFactoryRegistry(IEqualityComparer<TKey>? comparer)
        {
            _factories = new ConcurrentDictionary<TKey, Lazy<TFactory>>(comparer ?? EqualityComparer<TKey>.Default);
        }

        /// <summary>
        /// Gets a snapshot of the keys of all registered factories.
        /// </summary>
        /// <remarks>
        /// The order of the keys is unspecified. Registrations made after the property was read are not reflected in the
        /// returned collection.
        /// </remarks>
        public IReadOnlyCollection<TKey> Keys
        {
            get { return _factories.Keys.ToArray(); }
        }

        /// <summary>
        /// Registers an existing factory instance under the specified key.
        /// </summary>
        /// <param name="key">The key that identifies the factory.</param>
        /// <param name="factory">The factory to register.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="key"/> or <paramref name="factory"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">A factory is already registered under <paramref name="key"/>.</exception>
        public void Register(TKey key, TFactory factory)
        {
            var validFactory = factory ?? throw new ArgumentNullException(nameof(factory));

            Add(key, new Lazy<TFactory>(() => validFactory, LazyThreadSafetyMode.ExecutionAndPublication));
        }

        /// <summary>
        /// Registers a creator that builds the factory the first time it is requested under the specified key.
        /// </summary>
        /// <param name="key">The key that identifies the factory.</param>
        /// <param name="creator">
        /// A delegate that creates the factory. It is invoked at most once, and it must not return <see langword="null"/>.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="key"/> or <paramref name="creator"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">A factory is already registered under <paramref name="key"/>.</exception>
        /// <remarks>
        /// If the creator returns <see langword="null"/>, requesting the key throws
        /// <see cref="InvalidOperationException"/>.
        /// </remarks>
        public void Register(TKey key, Func<TFactory> creator)
        {
            var validCreator = creator ?? throw new ArgumentNullException(nameof(creator));

            Add(
                key,
                new Lazy<TFactory>(
                    () => CreateFactory(key, validCreator),
                    LazyThreadSafetyMode.ExecutionAndPublication));
        }

        /// <summary>
        /// Removes the factory that is registered under the specified key.
        /// </summary>
        /// <param name="key">The key that identifies the factory.</param>
        /// <returns>
        /// <see langword="true"/> if a factory was removed; <see langword="false"/> if no factory was registered under
        /// <paramref name="key"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Factories that were already returned to callers are not affected. The key can be registered again afterwards.
        /// </remarks>
        public bool Unregister(TKey key)
        {
            return _factories.TryRemove(key, out _);
        }

        /// <summary>
        /// Determines whether a factory is registered under the specified key.
        /// </summary>
        /// <param name="key">The key to look for.</param>
        /// <returns>
        /// <see langword="true"/> if a factory is registered under <paramref name="key"/>; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// This method never invokes a creator.
        /// </remarks>
        public bool IsRegistered(TKey key)
        {
            return _factories.ContainsKey(key);
        }

        /// <summary>
        /// Gets the factory that is registered under the specified key, creating it first if it was registered as a
        /// creator and has not been requested yet.
        /// </summary>
        /// <param name="key">The key that identifies the factory.</param>
        /// <returns>The factory registered under <paramref name="key"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <exception cref="KeyNotFoundException">No factory is registered under <paramref name="key"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// The creator returned <see langword="null"/>, or it requested its own key.
        /// </exception>
        /// <remarks>
        /// An exception thrown by the creator is cached and rethrown by every later request for the same key.
        /// </remarks>
        public TFactory Get(TKey key)
        {
            if (!_factories.TryGetValue(key, out var entry))
            {
                throw new KeyNotFoundException($"No factory is registered for the key '{key}'.");
            }

            return entry.Value;
        }

        /// <summary>
        /// Gets the factory that is registered under the specified key, or <see langword="null"/> if there is none.
        /// </summary>
        /// <param name="key">The key that identifies the factory.</param>
        /// <returns>
        /// The factory registered under <paramref name="key"/>, or <see langword="null"/> if no factory is registered
        /// under it.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// The creator returned <see langword="null"/>, or it requested its own key.
        /// </exception>
        /// <remarks>
        /// Apart from the missing-key case, this method behaves like <see cref="Get"/>, including lazy creation and the
        /// caching of creator failures.
        /// </remarks>
        public TFactory? GetOrDefault(TKey key)
        {
            return _factories.TryGetValue(key, out var entry) ? entry.Value : null;
        }

        private static TFactory CreateFactory(TKey key, Func<TFactory> creator)
        {
            var factory = creator();
            if (factory == null)
            {
                throw new InvalidOperationException($"The creator registered for the key '{key}' returned null.");
            }

            return factory;
        }

        private void Add(TKey key, Lazy<TFactory> entry)
        {
            if (!_factories.TryAdd(key, entry))
            {
                throw new ArgumentException($"A factory is already registered for the key '{key}'.", nameof(key));
            }
        }
    }
}
