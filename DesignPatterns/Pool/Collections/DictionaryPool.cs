using System.Collections.Generic;

namespace DesignPatterns.Pool.Collections
{
    /// <summary>Shared default-comparer dictionary pool bucketed by count. See <see cref="CollectionsPool"/>.</summary>
    public static class DictionaryPool<TKey, TValue> where TKey : notnull
    {
        private static readonly BucketStorage<Dictionary<TKey, TValue>> Storage =
            new BucketStorage<Dictionary<TKey, TValue>>(ClearAndMeasure, true);

        /// <summary>Gets an atomic snapshot.</summary>
        public static CollectionPoolStatistics Statistics => Storage.Statistics;

        /// <summary>Atomically replaces limits, drops cached entries and resets statistics.</summary>
        public static void Configure(CollectionPoolOptions options) => Storage.Configure(options);

        /// <summary>Rents an empty dictionary using a non-negative size hint.</summary>
        public static Dictionary<TKey, TValue> Rent(int sizeHint = 0)
            => Storage.Take(sizeHint) ?? new Dictionary<TKey, TValue>(sizeHint);

        /// <summary>Clears the dictionary and discards custom comparers.</summary>
        public static void Return(Dictionary<TKey, TValue> collection) => Storage.Return(collection);

        private static int ClearAndMeasure(Dictionary<TKey, TValue> item, int limit)
        {
            var count = item.Count;
            item.Clear();
#if NET8_0_OR_GREATER
            if (item.EnsureCapacity(0) > limit)
            {
                return -1;
            }
#endif
            return ReferenceEquals(item.Comparer, EqualityComparer<TKey>.Default) ? count : -1;
        }
    }
}
