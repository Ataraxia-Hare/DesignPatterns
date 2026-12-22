namespace DesignPatterns.Pool.Collections
{
    /// <summary>Atomic snapshot of one pool since its last configuration, taken under its lock.</summary>
    public readonly struct CollectionPoolStatistics
    {
        internal CollectionPoolStatistics(long hits, long misses, long returns, int retained, long discarded)
        {
            HitCount = hits;
            MissCount = misses;
            ReturnCount = returns;
            RetainedCount = retained;
            DiscardedCount = discarded;
        }

        /// <summary>Number of lookups, including misses before construction.</summary>
        public long RentCount => HitCount + MissCount;

        /// <summary>Number of non-null returns, including duplicates and rejected instances.</summary>
        public long ReturnCount { get; }

        /// <summary>Lookups satisfied from the cache.</summary>
        public long HitCount { get; }

        /// <summary>Lookups requiring a new instance.</summary>
        public long MissCount { get; }

        /// <summary>Occupied slots after pruning observed dead weak references.</summary>
        public int RetainedCount { get; }

        /// <summary>Rejected returns plus weak entries observed to have expired.</summary>
        public long DiscardedCount { get; }
    }
}
