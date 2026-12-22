using System;

namespace DesignPatterns.Pool.Collections
{
    /// <summary>Immutable limits applied independently to each closed collection type.</summary>
    public sealed class CollectionPoolOptions
    {
        /// <summary>Creates non-negative limits. A zero count limit disables caching.</summary>
        public CollectionPoolOptions(int maxRetainedPerBucket = 4, int maxRetainedCapacity = 4096,
            int maxRetainedTotal = 32)
        {
            MaxRetainedPerBucket = Validate(maxRetainedPerBucket, nameof(maxRetainedPerBucket));
            MaxRetainedCapacity = Validate(maxRetainedCapacity, nameof(maxRetainedCapacity));
            MaxRetainedTotal = Validate(maxRetainedTotal, nameof(maxRetainedTotal));
        }

        /// <summary>Maximum number of instances in one size class.</summary>
        public int MaxRetainedPerBucket { get; }

        /// <summary>
        /// Largest accepted size and, where observable, backing capacity in elements.
        /// On .NET Standard 2.0 only lists expose capacity; other types use count before clearing.
        /// </summary>
        public int MaxRetainedCapacity { get; }

        /// <summary>Maximum number of instances across all buckets of one pool.</summary>
        public int MaxRetainedTotal { get; }

        private static int Validate(int value, string name)
        {
            return value >= 0 ? value : throw new ArgumentOutOfRangeException(name);
        }
    }
}
