using System.Collections.Generic;

namespace DesignPatterns.Pool.Collections
{
    /// <summary>Shared default-comparer set pool bucketed by count. See <see cref="CollectionsPool"/>.</summary>
    public static class HashSetPool<T>
    {
        private static readonly BucketStorage<HashSet<T>> Storage = new BucketStorage<HashSet<T>>(ClearAndMeasure, true);

        /// <summary>Gets an atomic snapshot.</summary>
        public static CollectionPoolStatistics Statistics => Storage.Statistics;

        /// <summary>Atomically replaces limits, drops cached entries and resets statistics.</summary>
        public static void Configure(CollectionPoolOptions options) => Storage.Configure(options);

        /// <summary>Rents an empty set using a non-negative size hint.</summary>
        public static HashSet<T> Rent(int sizeHint = 0)
        {
#if NETSTANDARD2_0
            return Storage.Take(sizeHint) ?? new HashSet<T>();
#else
            return Storage.Take(sizeHint) ?? new HashSet<T>(sizeHint);
#endif
        }

        /// <summary>Clears the set and discards custom comparers.</summary>
        public static void Return(HashSet<T> collection) => Storage.Return(collection);

        private static int ClearAndMeasure(HashSet<T> item, int limit)
        {
            var count = item.Count;
            item.Clear();
#if NET8_0_OR_GREATER
            if (item.EnsureCapacity(0) > limit)
            {
                return -1;
            }
#endif
            return ReferenceEquals(item.Comparer, EqualityComparer<T>.Default) ? count : -1;
        }
    }
}
