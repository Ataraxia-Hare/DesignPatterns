using System.Collections.Generic;

namespace DesignPatterns.Pool.Collections
{
    /// <summary>Shared list pool bucketed by actual capacity. See <see cref="CollectionsPool"/> for ownership rules.</summary>
    public static class ListPool<T>
    {
        private static readonly BucketStorage<List<T>> Storage = new BucketStorage<List<T>>(ClearAndMeasure);

        /// <summary>Gets an atomic snapshot.</summary>
        public static CollectionPoolStatistics Statistics => Storage.Statistics;

        /// <summary>Atomically replaces limits, drops cached entries and resets statistics.</summary>
        public static void Configure(CollectionPoolOptions options) => Storage.Configure(options);

        /// <summary>Rents an empty list using a non-negative size hint.</summary>
        public static List<T> Rent(int sizeHint = 0) => Storage.Take(sizeHint) ?? new List<T>(sizeHint);

        /// <summary>Clears the list without changing its capacity and attempts to cache it.</summary>
        public static void Return(List<T> collection) => Storage.Return(collection);

        private static int ClearAndMeasure(List<T> item, int limit)
        {
            item.Clear();
            return item.Capacity;
        }
    }
}
