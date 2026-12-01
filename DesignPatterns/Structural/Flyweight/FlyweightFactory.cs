using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A thread-safe flyweight factory that creates the flyweight for a key the first time it is requested and keeps
    /// sharing it until it is removed.
    /// </summary>
    /// <typeparam name="TKey">
    /// The type of the keys that identify the flyweights. A key holds the intrinsic state of a flyweight, so it should
    /// be immutable and implement value equality. A composite key can be a <see cref="ValueTuple{T1, T2}"/> or a custom
    /// struct.
    /// </typeparam>
    /// <typeparam name="TFlyweight">
    /// The type of the flyweights. It is typically an interface that exposes operations taking the extrinsic state as
    /// arguments, so that clients only see the operations and never the shared object behind them.
    /// </typeparam>
    /// <remarks>
    /// The factory plays the role of the flyweight factory: clients receive flyweights only from
    /// <see cref="GetFlyweight"/>, which returns the existing instance for an equal key instead of creating another
    /// one. The key stands for the intrinsic state of the flyweight, which is the same for every use. The extrinsic
    /// state differs from use to use, so it stays with the client and is passed to the operations of the flyweight.
    /// Because many clients share a flyweight, it must be immutable, or at least thread-safe.
    /// <para>
    /// All members can be called concurrently. The creator runs at most once for a key at a time: concurrent first
    /// requests for the same key wait for that single invocation and share the flyweight it returned, while creators
    /// for different keys run in parallel. A creator may request other keys from the same factory, but requesting its
    /// own key throws <see cref="InvalidOperationException"/>, and creators on different threads that wait for each
    /// other's keys deadlock.
    /// </para>
    /// <para>
    /// A failure of the creator is not cached. If it throws or returns <see langword="null"/>, the requests that were
    /// waiting for that invocation receive the failure, and the next request invokes the creator again, which allows
    /// recovering from transient failures such as an unavailable file or network connection.
    /// </para>
    /// <para>
    /// The factory holds a strong reference to every flyweight it shares until <see cref="Remove"/> or
    /// <see cref="Clear"/> is called, and it never disposes a flyweight. If flyweights should be released as soon as
    /// no client uses them anymore, use a weak-reference flyweight factory instead.
    /// </para>
    /// </remarks>
    public sealed class FlyweightFactory<TKey, TFlyweight> : IFlyweightFactory<TKey, TFlyweight>
        where TKey : notnull
        where TFlyweight : class
    {
        private readonly ConcurrentDictionary<TKey, Lazy<TFlyweight>> _flyweights;
        private readonly Func<TKey, TFlyweight> _creator;

        /// <summary>
        /// Initializes a new instance of the <see cref="FlyweightFactory{TKey, TFlyweight}"/> class that compares keys
        /// with the default equality comparer of <typeparamref name="TKey"/>.
        /// </summary>
        /// <param name="creator">
        /// A delegate that creates the flyweight for a key. It is invoked at most once for a key while the flyweight is
        /// shared, and it must not return <see langword="null"/>.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="creator"/> is <see langword="null"/>.</exception>
        public FlyweightFactory(Func<TKey, TFlyweight> creator)
            : this(creator, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="FlyweightFactory{TKey, TFlyweight}"/> class that compares keys
        /// with the specified comparer.
        /// </summary>
        /// <param name="creator">
        /// A delegate that creates the flyweight for a key. It is invoked at most once for a key while the flyweight is
        /// shared, and it must not return <see langword="null"/>. If the comparer treats several keys as equal, the
        /// creator receives the key of the request that triggered the creation.
        /// </param>
        /// <param name="comparer">
        /// The comparer to use for the keys, for example <see cref="StringComparer.OrdinalIgnoreCase"/>, or
        /// <see langword="null"/> to use the default equality comparer of <typeparamref name="TKey"/>.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="creator"/> is <see langword="null"/>.</exception>
        public FlyweightFactory(Func<TKey, TFlyweight> creator, IEqualityComparer<TKey>? comparer)
        {
            _creator = creator ?? throw new ArgumentNullException(nameof(creator));
            _flyweights = new ConcurrentDictionary<TKey, Lazy<TFlyweight>>(comparer ?? EqualityComparer<TKey>.Default);
        }

        /// <summary>
        /// Gets the number of flyweights that the factory shares.
        /// </summary>
        /// <remarks>
        /// A flyweight that is still being created is not counted. The count is determined by walking through the
        /// flyweights, so it takes time proportional to their number, and changes made by other threads while it is
        /// being determined may or may not be included.
        /// </remarks>
        public int Count
        {
            get
            {
                var count = 0;
                foreach (var pair in _flyweights)
                {
                    if (pair.Value.IsValueCreated)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// Gets a snapshot of the keys of all flyweights that the factory shares.
        /// </summary>
        /// <remarks>
        /// The order of the keys is unspecified. A flyweight that is still being created is not included, and changes
        /// made after the property was read are not reflected in the returned collection.
        /// </remarks>
        public IReadOnlyCollection<TKey> Keys
        {
            get
            {
                var keys = new List<TKey>();
                foreach (var pair in _flyweights)
                {
                    if (pair.Value.IsValueCreated)
                    {
                        keys.Add(pair.Key);
                    }
                }

                return keys;
            }
        }

        /// <summary>
        /// Gets the flyweight that is shared for the specified key, creating it first if the factory does not share one
        /// yet.
        /// </summary>
        /// <param name="key">The key that identifies the flyweight.</param>
        /// <returns>
        /// The flyweight for <paramref name="key"/>. Requests with equal keys return the same instance until the
        /// flyweight is removed from the factory.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// The creator returned <see langword="null"/>, or it requested its own key.
        /// </exception>
        /// <remarks>
        /// An exception thrown by the creator is propagated to the callers that were waiting for it and is not cached,
        /// so the next request for the same key invokes the creator again.
        /// </remarks>
        public TFlyweight GetFlyweight(TKey key)
        {
            if (!_flyweights.TryGetValue(key, out var entry))
            {
                entry = _flyweights.GetOrAdd(key, CreateEntry(key));
            }

            return entry.Value;
        }

        /// <summary>
        /// Gets the flyweight that the factory shares for the specified key, if there is one. Unlike
        /// <see cref="GetFlyweight"/>, this method never creates a flyweight.
        /// </summary>
        /// <param name="key">The key that identifies the flyweight.</param>
        /// <param name="flyweight">
        /// When this method returns <see langword="true"/>, contains the flyweight that is shared for
        /// <paramref name="key"/>; otherwise, <see langword="null"/>.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if the factory shares a flyweight for <paramref name="key"/>; otherwise,
        /// <see langword="false"/>. A flyweight that is still being created does not count as shared.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        public bool TryGetFlyweight(TKey key, [NotNullWhen(true)] out TFlyweight? flyweight)
        {
            if (_flyweights.TryGetValue(key, out var entry) && entry.IsValueCreated)
            {
                flyweight = entry.Value;
                return true;
            }

            flyweight = null;
            return false;
        }

        /// <summary>
        /// Determines whether the factory shares a flyweight for the specified key.
        /// </summary>
        /// <param name="key">The key to look for.</param>
        /// <returns>
        /// <see langword="true"/> if the factory shares a flyweight for <paramref name="key"/>; otherwise,
        /// <see langword="false"/>. A flyweight that is still being created does not count as shared.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// This method never invokes the creator.
        /// </remarks>
        public bool Contains(TKey key)
        {
            return _flyweights.TryGetValue(key, out var entry) && entry.IsValueCreated;
        }

        /// <summary>
        /// Stops sharing the flyweight of the specified key.
        /// </summary>
        /// <param name="key">The key that identifies the flyweight.</param>
        /// <returns>
        /// <see langword="true"/> if the factory shared a flyweight for <paramref name="key"/> and no longer does;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Clients that already hold the flyweight are not affected, and the factory does not dispose it. The next
        /// request for <paramref name="key"/> creates a new flyweight, which is a different instance. A flyweight that
        /// is still being created is not removed.
        /// </remarks>
        public bool Remove(TKey key)
        {
            return _flyweights.TryGetValue(key, out var entry) && entry.IsValueCreated && RemoveEntry(key, entry);
        }

        /// <summary>
        /// Stops sharing all flyweights.
        /// </summary>
        /// <remarks>
        /// Clients that already hold a flyweight are not affected, and the factory does not dispose the flyweights. The
        /// next request for a key creates a new flyweight, which is a different instance. Flyweights that are still
        /// being created are not removed.
        /// </remarks>
        public void Clear()
        {
            foreach (var pair in _flyweights)
            {
                if (pair.Value.IsValueCreated)
                {
                    RemoveEntry(pair.Key, pair.Value);
                }
            }
        }

        private Lazy<TFlyweight> CreateEntry(TKey key)
        {
            Lazy<TFlyweight>? entry = null;
            entry = new Lazy<TFlyweight>(
                () => Create(key, entry!),
                LazyThreadSafetyMode.ExecutionAndPublication);

            return entry;
        }

        private TFlyweight Create(TKey key, Lazy<TFlyweight> entry)
        {
            try
            {
                return _creator(key) ?? throw new InvalidOperationException(
                    $"The creator returned null for the key '{key}'.");
            }
            catch
            {
                RemoveEntry(key, entry);
                throw;
            }
        }

        private bool RemoveEntry(TKey key, Lazy<TFlyweight> entry)
        {
            // Removing the pair, not just the key, keeps a newer entry that was added for the key in the meantime.
            return ((ICollection<KeyValuePair<TKey, Lazy<TFlyweight>>>)_flyweights).Remove(
                new KeyValuePair<TKey, Lazy<TFlyweight>>(key, entry));
        }
    }
}
