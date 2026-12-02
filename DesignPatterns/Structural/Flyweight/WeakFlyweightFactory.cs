using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A thread-safe flyweight factory that keeps weak references to flyweights, allowing the garbage collector to
    /// reclaim a flyweight when no client uses it anymore.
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
    /// The key stands for the intrinsic state of a flyweight, which is the same for every use. The extrinsic state
    /// differs from use to use, so it stays with the client and is passed to the operations of the flyweight. Because
    /// many clients share a flyweight, it must be immutable, or at least thread-safe.
    /// <para>
    /// All members can be called concurrently. The creator runs once at a time for a key while the corresponding entry
    /// remains in the pool. A creator may request other keys from the same factory, but requesting its own key throws
    /// <see cref="InvalidOperationException"/>, and creators on different threads that wait for each other's keys can
    /// deadlock.
    /// </para>
    /// <para>
    /// The factory never disposes a flyweight. The garbage collector reclaims a flyweight only after no client has a
    /// strong reference to it; when that happens, a later request creates a new instance. Garbage collection is
    /// non-deterministic, so a dead entry may remain in the map until <see cref="Purge"/> or an automatic purge removes
    /// it. The factory uses an amortized cleanup policy so dead entries do not accumulate indefinitely.
    /// </para>
    /// </remarks>
    public sealed class WeakFlyweightFactory<TKey, TFlyweight> : IFlyweightFactory<TKey, TFlyweight>
        where TKey : notnull
        where TFlyweight : class
    {
        private const int MinimumPurgeThreshold = 16;

        private readonly ConcurrentDictionary<TKey, Entry> _entries;
        private readonly Func<TKey, TFlyweight> _creator;
        private int _newEntriesSincePurge;
        private int _purgeThreshold = MinimumPurgeThreshold;
        private int _isPurging;

        /// <summary>
        /// Initializes a new instance of the <see cref="WeakFlyweightFactory{TKey, TFlyweight}"/> class that compares
        /// keys with the default equality comparer of <typeparamref name="TKey"/>.
        /// </summary>
        /// <param name="creator">
        /// A delegate that creates the flyweight for a key. It is invoked when no live flyweight is shared for that
        /// key, and it must not return <see langword="null"/>.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="creator"/> is <see langword="null"/>.</exception>
        public WeakFlyweightFactory(Func<TKey, TFlyweight> creator)
            : this(creator, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="WeakFlyweightFactory{TKey, TFlyweight}"/> class that compares
        /// keys with the specified comparer.
        /// </summary>
        /// <param name="creator">
        /// A delegate that creates the flyweight for a key. It is invoked when no live flyweight is shared for that
        /// key, and it must not return <see langword="null"/>.
        /// </param>
        /// <param name="comparer">
        /// The comparer to use for the keys, for example <see cref="StringComparer.OrdinalIgnoreCase"/>, or
        /// <see langword="null"/> to use the default equality comparer of <typeparamref name="TKey"/>.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="creator"/> is <see langword="null"/>.</exception>
        public WeakFlyweightFactory(Func<TKey, TFlyweight> creator, IEqualityComparer<TKey>? comparer)
        {
            _creator = creator ?? throw new ArgumentNullException(nameof(creator));
            _entries = new ConcurrentDictionary<TKey, Entry>(comparer ?? EqualityComparer<TKey>.Default);
        }

        /// <summary>
        /// Gets the number of live flyweights that the factory shares.
        /// </summary>
        /// <remarks>
        /// Flyweights that are still being created or have already been collected are not counted. The count is
        /// determined by walking through the entries, so it takes time proportional to their number, and changes made
        /// by other threads while it is being determined may or may not be included.
        /// </remarks>
        public int Count
        {
            get
            {
                var count = 0;
                foreach (var pair in _entries)
                {
                    if (pair.Value.TryGetFlyweight(out _))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// Gets a snapshot of the keys of all live flyweights that the factory shares.
        /// </summary>
        /// <remarks>
        /// The order of the keys is unspecified. Flyweights that are still being created or have already been collected
        /// are not included, and changes made after the property was read are not reflected in the returned collection.
        /// </remarks>
        public IReadOnlyCollection<TKey> Keys
        {
            get
            {
                var keys = new List<TKey>();
                foreach (var pair in _entries)
                {
                    if (pair.Value.TryGetFlyweight(out _))
                    {
                        keys.Add(pair.Key);
                    }
                }

                return keys;
            }
        }

        /// <summary>
        /// Gets the flyweight that is shared for the specified key, creating it if there is no live one yet.
        /// </summary>
        /// <param name="key">The key that identifies the flyweight.</param>
        /// <returns>The live flyweight for <paramref name="key"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// The creator returned <see langword="null"/>, or it requested its own key.
        /// </exception>
        /// <remarks>
        /// As long as any client holds a strong reference to the flyweight, later requests for an equal key return that
        /// same instance. Once every client releases it and the garbage collector reclaims it, a later request creates
        /// a new flyweight.
        /// </remarks>
        public TFlyweight GetFlyweight(TKey key)
        {
            while (true)
            {
                if (!_entries.TryGetValue(key, out var entry))
                {
                    entry = new Entry();
                    if (!_entries.TryAdd(key, entry))
                    {
                        continue;
                    }

                    OnEntryAdded();
                }
                else if (entry.IsObsolete)
                {
                    var replacement = new Entry();
                    if (!_entries.TryUpdate(key, replacement, entry))
                    {
                        continue;
                    }

                    entry = replacement;
                    OnEntryAdded();
                }

                if (entry.TryGetFlyweight(out var flyweight))
                {
                    return flyweight;
                }

                try
                {
                    flyweight = entry.GetOrCreate(_creator, key);
                    if (flyweight != null)
                    {
                        return flyweight;
                    }
                }
                catch
                {
                    RemoveEntry(key, entry);
                    throw;
                }
            }
        }

        /// <summary>
        /// Gets the live flyweight that the factory shares for the specified key, if there is one. Unlike
        /// <see cref="GetFlyweight"/>, this method never creates a flyweight.
        /// </summary>
        /// <param name="key">The key that identifies the flyweight.</param>
        /// <param name="flyweight">
        /// When this method returns <see langword="true"/>, contains the live flyweight that is shared for
        /// <paramref name="key"/>; otherwise, <see langword="null"/>.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if the factory shares a live flyweight for <paramref name="key"/>; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        public bool TryGetFlyweight(TKey key, [NotNullWhen(true)] out TFlyweight? flyweight)
        {
            if (_entries.TryGetValue(key, out var entry))
            {
                return entry.TryGetFlyweight(out flyweight);
            }

            flyweight = null;
            return false;
        }

        /// <summary>
        /// Determines whether the factory shares a live flyweight for the specified key.
        /// </summary>
        /// <param name="key">The key to look for.</param>
        /// <returns>
        /// <see langword="true"/> if the factory shares a live flyweight for <paramref name="key"/>; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// This method never invokes the creator. A collected flyweight is not considered present, even before its
        /// entry is removed from the map.
        /// </remarks>
        public bool Contains(TKey key)
        {
            return _entries.TryGetValue(key, out var entry) && entry.TryGetFlyweight(out _);
        }

        /// <summary>
        /// Stops sharing the flyweight of the specified key.
        /// </summary>
        /// <param name="key">The key that identifies the flyweight.</param>
        /// <returns>
        /// <see langword="true"/> if an entry for <paramref name="key"/> was removed; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Clients that already hold the flyweight are not affected, and the factory never disposes it. Removing an
        /// entry while its flyweight is being created does not cancel that creation, but a later request may create a
        /// different flyweight for the same key.
        /// </remarks>
        public bool Remove(TKey key)
        {
            return _entries.TryGetValue(key, out var entry) && RemoveEntry(key, entry);
        }

        /// <summary>
        /// Stops sharing all flyweights by removing their entries from the pool.
        /// </summary>
        /// <remarks>
        /// Clients that already hold a flyweight are not affected, and the factory never disposes the flyweights.
        /// Removing an entry while its flyweight is being created does not cancel that creation, but a later request
        /// may create a different flyweight for the same key.
        /// </remarks>
        public void Clear()
        {
            foreach (var pair in _entries)
            {
                RemoveEntry(pair.Key, pair.Value);
            }
        }

        /// <summary>
        /// Removes entries whose flyweights have been garbage collected.
        /// </summary>
        /// <returns>The number of collected flyweight entries removed from the pool.</returns>
        /// <remarks>
        /// A client may still hold a flyweight while this method is running; only entries whose weak references have no
        /// live target at the time they are checked are removed. A later request for a removed key creates a new
        /// flyweight. This method does not force garbage collection.
        /// </remarks>
        public int Purge()
        {
            if (Interlocked.CompareExchange(ref _isPurging, 1, 0) != 0)
            {
                return 0;
            }

            try
            {
                Interlocked.Exchange(ref _newEntriesSincePurge, 0);
                var removedCount = PurgeCollectedEntries();
                Volatile.Write(ref _purgeThreshold, Math.Max(MinimumPurgeThreshold, _entries.Count));
                return removedCount;
            }
            finally
            {
                Volatile.Write(ref _isPurging, 0);
            }
        }

        private void OnEntryAdded()
        {
            if (Interlocked.Increment(ref _newEntriesSincePurge) < Volatile.Read(ref _purgeThreshold) ||
                Interlocked.CompareExchange(ref _isPurging, 1, 0) != 0)
            {
                return;
            }

            try
            {
                Interlocked.Exchange(ref _newEntriesSincePurge, 0);
                PurgeCollectedEntries();
                Volatile.Write(ref _purgeThreshold, Math.Max(MinimumPurgeThreshold, _entries.Count));
            }
            finally
            {
                Volatile.Write(ref _isPurging, 0);
            }
        }

        private int PurgeCollectedEntries()
        {
            var removedCount = 0;
            foreach (var pair in _entries)
            {
                if (pair.Value.IsObsolete && RemoveEntry(pair.Key, pair.Value))
                {
                    removedCount++;
                }
            }

            return removedCount;
        }

        private bool RemoveEntry(TKey key, Entry entry)
        {
            return ((ICollection<KeyValuePair<TKey, Entry>>)_entries).Remove(new KeyValuePair<TKey, Entry>(key, entry));
        }

        private sealed class Entry
        {
            private readonly object _gate = new object();
            private WeakReference<TFlyweight>? _reference;
            private bool _isCreating;
            private bool _isFailed;

            public bool IsObsolete
            {
                get
                {
                    if (Volatile.Read(ref _isFailed))
                    {
                        return true;
                    }

                    var reference = Volatile.Read(ref _reference);
                    return reference != null && !reference.TryGetTarget(out _);
                }
            }

            public bool TryGetFlyweight([NotNullWhen(true)] out TFlyweight? flyweight)
            {
                var reference = Volatile.Read(ref _reference);
                if (reference != null && reference.TryGetTarget(out flyweight))
                {
                    return true;
                }

                flyweight = null;
                return false;
            }

            public TFlyweight? GetOrCreate(Func<TKey, TFlyweight> creator, TKey key)
            {
                lock (_gate)
                {
                    if (Volatile.Read(ref _isFailed))
                    {
                        return null;
                    }

                    var reference = Volatile.Read(ref _reference);
                    if (reference != null)
                    {
                        return reference.TryGetTarget(out var existing) ? existing : null;
                    }

                    if (_isCreating)
                    {
                        throw new InvalidOperationException(
                            $"The creator for the key '{key}' requested its own flyweight.");
                    }

                    _isCreating = true;
                    try
                    {
                        var flyweight = creator(key) ?? throw new InvalidOperationException(
                            $"The creator returned null for the key '{key}'.");
                        Volatile.Write(ref _reference, new WeakReference<TFlyweight>(flyweight));
                        return flyweight;
                    }
                    catch
                    {
                        Volatile.Write(ref _isFailed, true);
                        throw;
                    }
                    finally
                    {
                        _isCreating = false;
                    }
                }
            }
        }
    }
}
