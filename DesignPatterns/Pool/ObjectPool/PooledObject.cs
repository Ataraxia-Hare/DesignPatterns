namespace DesignPatterns.Pool
{
    /// <summary>Provides a lazily initialized, independent <see cref="ObjectPool{T}"/> for each closed type.</summary>
    /// <typeparam name="T">The concrete type deriving from this class with itself as the type argument.</typeparam>
    /// <remarks>
    /// Pool operations are thread-safe, but access to borrowed instances is not synchronized.
    /// Return each borrow at most once, only after all consumers have finished. Do not access the
    /// instance after returning it. The pool does not detect duplicate returns.
    /// </remarks>
    public abstract class PooledObject<T> : IPoolObject where T : PooledObject<T>, new()
    {
        /// <summary>Clears all borrower-specific state before the instance can be cached.</summary>
        /// <remarks>Runs outside the pool lock and may run concurrently on different instances.</remarks>
        public abstract void Reset();

        /// <summary>Rents an idle instance or constructs a new one without calling <see cref="Reset"/>.</summary>
        /// <returns>A non-null instance for the caller's exclusive use until returned.</returns>
        public static T Rent() => Holder.Pool.Get();

        /// <summary>Resets the instance and caches it if the default idle capacity allows.</summary>
        /// <param name="obj">The rented instance, or null to do nothing.</param>
        /// <remarks>
        /// Reset runs even when the pool is full. If it throws, the exception propagates
        /// and the instance is not cached.
        /// </remarks>
        public static void Return(T? obj)
        {
            if (obj != null)
            {
                Holder.Pool.Release(obj);
            }
        }

        /// <summary>Removes idle instances of <typeparamref name="T"/> without resetting or disposing them.</summary>
        /// <remarks>
        /// Clearing is serialized with cache insertion and removal. Returns still resetting at the
        /// clear are discarded. Already rented instances remain valid and may be returned afterward.
        /// </remarks>
        public static void Clear() => Holder.Pool.Clear();

        private static class Holder
        {
            internal static readonly ObjectPool<T> Pool;

            static Holder()
            {
                Pool = new ObjectPool<T>(Create, ResetItem);
            }

            private static T Create() => new T();

            private static T ResetItem(T item)
            {
                item.Reset();
                return item;
            }
        }
    }
}
