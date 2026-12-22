using System.Collections.Generic;

namespace DesignPatterns.Pool.Collections
{
    /// <summary>Shared stack pool bucketed by count. See <see cref="CollectionsPool"/>.</summary>
    public static class StackPool<T>
    {
        private static readonly BucketStorage<Stack<T>> Storage = new BucketStorage<Stack<T>>(ClearAndMeasure, true);

        /// <summary>Gets an atomic snapshot.</summary>
        public static CollectionPoolStatistics Statistics => Storage.Statistics;

        /// <summary>Atomically replaces limits, drops cached entries and resets statistics.</summary>
        public static void Configure(CollectionPoolOptions options) => Storage.Configure(options);

        /// <summary>Rents an empty stack using a non-negative size hint.</summary>
        public static Stack<T> Rent(int sizeHint = 0) => Storage.Take(sizeHint) ?? new Stack<T>(sizeHint);

        /// <summary>Clears the stack and attempts to cache it.</summary>
        public static void Return(Stack<T> collection) => Storage.Return(collection);

        private static int ClearAndMeasure(Stack<T> item, int limit)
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
