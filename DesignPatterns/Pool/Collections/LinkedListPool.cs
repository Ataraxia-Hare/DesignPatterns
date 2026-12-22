using System.Collections.Generic;

namespace DesignPatterns.Pool.Collections
{
    /// <summary>Shared linked list pool bucketed by count. Nodes are not pooled. See <see cref="CollectionsPool"/>.</summary>
    public static class LinkedListPool<T>
    {
        private static readonly BucketStorage<LinkedList<T>> Storage = new BucketStorage<LinkedList<T>>(ClearAndMeasure);

        /// <summary>Gets an atomic snapshot.</summary>
        public static CollectionPoolStatistics Statistics => Storage.Statistics;

        /// <summary>Atomically replaces limits, drops cached entries and resets statistics.</summary>
        public static void Configure(CollectionPoolOptions options) => Storage.Configure(options);

        /// <summary>Rents an empty linked list using a non-negative size hint.</summary>
        public static LinkedList<T> Rent(int sizeHint = 0) => Storage.Take(sizeHint) ?? new LinkedList<T>();

        /// <summary>Detaches the nodes and attempts to cache the list.</summary>
        public static void Return(LinkedList<T> collection) => Storage.Return(collection);

        private static int ClearAndMeasure(LinkedList<T> item, int limit)
        {
            var count = item.Count;
            item.Clear();
            return count;
        }
    }
}
