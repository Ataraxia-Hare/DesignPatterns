using System;
using System.Collections.Generic;
using System.Threading;

namespace DesignPatterns.Pool
{
    /// <summary>Provides thread-safe reuse of objects with a bounded idle cache.</summary>
    /// <typeparam name="T">The reference or value type to reuse. Null items are not supported.</typeparam>
    /// <remarks>
    /// Each borrower must return an item at most once and stop using it before returning it.
    /// The pool does not track borrowers or detect duplicate returns.
    /// Callbacks run outside the pool lock and may run concurrently. The pool never disposes items.
    /// </remarks>
    public sealed class ObjectPool<T>
    {
        private readonly object _gate = new object();
        private readonly Func<T> _factory;
        private readonly Func<T, T>? _reset;
        private readonly Stack<T> _items;
        private long _version;

        /// <summary>Creates an empty pool without invoking the factory.</summary>
        /// <param name="factory">Creates a non-null item. Each reference must be new to this pool.</param>
        /// <param name="reset">
        /// Optional function returning the non-null item to cache, even if it differs from the input.
        /// It must not return a reference already cached or in use.
        /// </param>
        /// <param name="maxCapacity">Maximum number of idle items, or zero to disable caching. Defaults to 32.</param>
        /// <exception cref="ArgumentNullException"><paramref name="factory"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxCapacity"/> is negative.</exception>
        public ObjectPool(Func<T> factory, Func<T, T>? reset = null, int maxCapacity = 32)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            MaxCapacity = maxCapacity >= 0 ? maxCapacity : throw new ArgumentOutOfRangeException(nameof(maxCapacity));
            _reset = reset;
            _items = new Stack<T>(Math.Min(maxCapacity, 32));
        }

        /// <summary>Gets the cache limit. The number of outstanding borrows is not limited.</summary>
        public int MaxCapacity { get; }

        /// <summary>Gets a snapshot of the number of items ready for reuse, excluding pending resets.</summary>
        public int Count
        {
            get
            {
                lock (_gate)
                {
                    return _items.Count;
                }
            }
        }

        /// <summary>Gets an idle item or calls the factory if the cache is empty.</summary>
        /// <returns>An item for the caller's exclusive use until it is returned.</returns>
        /// <remarks>Factory exceptions propagate without being cached.</remarks>
        /// <exception cref="InvalidOperationException">The factory returned null.</exception>
        public T Get()
        {
            lock (_gate)
            {
                if (_items.Count != 0)
                {
                    return _items.Pop();
                }
            }

            return _factory() ?? throw new InvalidOperationException("The factory returned null.");
        }

        /// <summary>Resets an item and caches it if space remains, otherwise discards it.</summary>
        /// <param name="item">The item to return.</param>
        /// <remarks>
        /// Reset runs even when caching is disabled or the cache is full. Exceptions propagate without caching
        /// the item. A concurrent <see cref="Clear"/> invalidates a return that began before the clear.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="item"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The reset function returned null.</exception>
        public void Release(T item)
        {
            var version = Volatile.Read(ref _version);
            var validItem = item ?? throw new ArgumentNullException(nameof(item));
            if (_reset != null)
            {
                validItem = _reset(validItem) ?? throw new InvalidOperationException("The reset function returned null.");
            }

            if (MaxCapacity == 0)
            {
                return;
            }

            lock (_gate)
            {
                if (version == _version && _items.Count < MaxCapacity)
                {
                    _items.Push(validItem);
                }
            }
        }

        /// <summary>Removes all idle items without resetting or disposing them.</summary>
        /// <remarks>Invalidates pending returns but does not affect outstanding borrows or later returns.</remarks>
        public void Clear()
        {
            lock (_gate)
            {
                _items.Clear();
                Interlocked.Increment(ref _version);
            }
        }
    }
}
