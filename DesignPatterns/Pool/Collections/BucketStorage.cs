using System;
using System.Collections.Generic;

namespace DesignPatterns.Pool.Collections
{
    internal sealed class BucketStorage<T> where T : class
    {
        private readonly object _gate = new object();
        private readonly Func<T, int, int> _clearAndMeasure;
        private readonly bool _weak;
        private CollectionPoolOptions _options = new CollectionPoolOptions();
        private Bucket?[] _buckets;
        private int _retained;
        private long _hits;
        private long _misses;
        private long _returns;
        private long _discarded;

        internal BucketStorage(Func<T, int, int> clearAndMeasure, bool hiddenCapacity = false)
        {
            _clearAndMeasure = clearAndMeasure;
#if NETSTANDARD2_0
            _weak = hiddenCapacity;
#else
            _weak = false;
#endif
            _buckets = new Bucket[Index(_options.MaxRetainedCapacity) + 1];
        }

        internal void Configure(CollectionPoolOptions options)
        {
            lock (_gate)
            {
                _options = options ?? throw new ArgumentNullException(nameof(options));
                _buckets = new Bucket[Index(options.MaxRetainedCapacity) + 1];
                _retained = 0;
                _hits = _misses = _returns = _discarded = 0;
            }
        }

        internal CollectionPoolStatistics Statistics
        {
            get
            {
                lock (_gate)
                {
                    if (_weak)
                    {
                        PruneAndCheckDuplicate(null);
                    }

                    return new CollectionPoolStatistics(_hits, _misses, _returns, _retained, _discarded);
                }
            }
        }

        internal T? Take(int sizeHint)
        {
            var size = sizeHint >= 0 ? sizeHint : throw new ArgumentOutOfRangeException(nameof(sizeHint));
            lock (_gate)
            {
                if (_retained != 0 && size <= _options.MaxRetainedCapacity)
                {
                    for (var i = Index(size); i < _buckets.Length; i++)
                    {
                        var bucket = _buckets[i];
                        while (bucket != null && bucket.Count != 0)
                        {
                            var item = bucket.Get(bucket.Count - 1);
                            bucket.Remove(bucket.Count - 1);
                            _retained--;
                            if (item != null)
                            {
                                _hits++;
                                return item;
                            }

                            _discarded++;
                        }
                    }
                }

                _misses++;
                return null;
            }
        }

        internal void Return(T collection)
        {
            var item = collection ?? throw new ArgumentNullException(nameof(collection));
            lock (_gate)
            {
                _returns++;
                // A cached item is already clear and its count may now indicate a different bucket.
                if (_retained != 0 && PruneAndCheckDuplicate(item))
                {
                    _discarded++;
                    return;
                }

                var size = _clearAndMeasure(item, _options.MaxRetainedCapacity);
                if (size < 0 || size > _options.MaxRetainedCapacity || _retained >= _options.MaxRetainedTotal ||
                    _options.MaxRetainedPerBucket == 0 || item.GetType() != typeof(T))
                {
                    _discarded++;
                    return;
                }

                var bucket = _buckets[Index(size)] ??= new Bucket();
                if (bucket.Count >= _options.MaxRetainedPerBucket)
                {
                    _discarded++;
                    return;
                }

                bucket.Add(item, _weak);
                _retained++;
            }
        }

        private bool PruneAndCheckDuplicate(T? candidate)
        {
            foreach (var bucket in _buckets)
            {
                if (bucket == null)
                {
                    continue;
                }

                for (var i = bucket.Count - 1; i >= 0; i--)
                {
                    var item = bucket.Get(i);
                    if (item == null)
                    {
                        bucket.Remove(i);
                        _retained--;
                        _discarded++;
                    }
                    else if (ReferenceEquals(item, candidate))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Zero and one share a bucket. Shifting size - 1 also handles int.MaxValue.
        private static int Index(int size)
        {
            var index = 0;
            for (var n = size - 1; n > 0; n >>= 1)
            {
                index++;
            }

            return index;
        }

        private sealed class Bucket
        {
            private readonly List<object?> _slots = new List<object?>();

            internal int Count { get; private set; }

            internal T? Get(int index)
            {
                var slot = _slots[index];
                if (slot is WeakReference<T> weak)
                {
                    weak.TryGetTarget(out var target);
                    return target;
                }

                return (T?)slot;
            }

            internal void Add(T item, bool weak)
            {
                if (Count == _slots.Count)
                {
                    _slots.Add(weak ? (object)new WeakReference<T>(item) : item);
                }
                else if (_slots[Count] is WeakReference<T> reference)
                {
                    reference.SetTarget(item);
                }
                else
                {
                    _slots[Count] = item;
                }

                Count++;
            }

            internal void Remove(int index)
            {
                var slot = _slots[index];
                _slots[index] = _slots[--Count];
                // Keep the weak handle for reuse; it cannot keep the rented collection alive.
                _slots[Count] = slot is WeakReference<T> ? slot : null;
            }
        }
    }
}
