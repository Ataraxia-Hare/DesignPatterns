using System.Collections.Generic;

namespace DesignPatterns.Pool.Collections
{
    /// <summary>Shared queue pool bucketed by count. See <see cref="CollectionsPool"/>.</summary>
    public static class QueuePool<T>
    {
        private static readonly BucketStorage<Queue<T>> Storage = new BucketStorage<Queue<T>>(ClearAndMeasure, true);

        /// <summary>Gets an atomic snapshot.</summary>
        public static CollectionPoolStatistics Statistics => Storage.Statistics;

        /// <summary>Atomically replaces limits, drops cached entries and resets statistics.</summary>
        public static void Configure(CollectionPoolOptions options) => Storage.Configure(options);

        /// <summary>Rents an empty queue using a non-negative size hint.</summary>
        public static Queue<T> Rent(int sizeHint = 0) => Storage.Take(sizeHint) ?? new Queue<T>(sizeHint);

        /// <summary>Clears the queue and attempts to cache it.</summary>
        public static void Return(Queue<T> collection) => Storage.Return(collection);

        private static int ClearAndMeasure(Queue<T> item, int limit)
        {
            var count = item.Count;
            item.Clear();
#if NET8_0_OR_GREATER
            if (item.EnsureCapacity(0) > limit)
            {
                return -1;
            }
#endif
            return count;
        }
    }
}
