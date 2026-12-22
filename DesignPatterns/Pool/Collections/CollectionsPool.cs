using System.Collections.Generic;

namespace DesignPatterns.Pool.Collections
{
    /// <summary>Thread-safe access to shared pools, one per closed collection type.</summary>
    /// <remarks>
    /// A non-negative size hint selects the smallest available power-of-two class at or above
    /// the requested class, not a guaranteed capacity. Zero and one share the first class.
    /// Return each instance exactly once and stop using it afterwards. A duplicate still in
    /// storage is ignored; an old reference cannot be distinguished from a new rental.
    /// Collections themselves are not synchronized. Null returns throw <see cref="System.ArgumentNullException"/>.
    /// On .NET Standard 2.0, pools with hidden backing capacity keep only weak references.
    /// </remarks>
    public static class CollectionsPool
    {
        /// <summary>Rents an empty list.</summary>
        public static List<T> RentList<T>(int sizeHint = 0) => ListPool<T>.Rent(sizeHint);

        /// <summary>Clears and returns a list.</summary>
        public static void Return<T>(List<T> collection) => ListPool<T>.Return(collection);

        /// <summary>Rents an empty set with the default comparer.</summary>
        public static HashSet<T> RentHashSet<T>(int sizeHint = 0) => HashSetPool<T>.Rent(sizeHint);

        /// <summary>Clears a set and caches it only if it uses the default comparer.</summary>
        public static void Return<T>(HashSet<T> collection) => HashSetPool<T>.Return(collection);

        /// <summary>Rents an empty dictionary with the default key comparer.</summary>
        public static Dictionary<TKey, TValue> RentDictionary<TKey, TValue>(int sizeHint = 0) where TKey : notnull
            => DictionaryPool<TKey, TValue>.Rent(sizeHint);

        /// <summary>Clears a dictionary and caches it only if it uses the default key comparer.</summary>
        public static void Return<TKey, TValue>(Dictionary<TKey, TValue> collection) where TKey : notnull
            => DictionaryPool<TKey, TValue>.Return(collection);

        /// <summary>Rents an empty queue.</summary>
        public static Queue<T> RentQueue<T>(int sizeHint = 0) => QueuePool<T>.Rent(sizeHint);

        /// <summary>Clears and returns a queue.</summary>
        public static void Return<T>(Queue<T> collection) => QueuePool<T>.Return(collection);

        /// <summary>Rents an empty stack.</summary>
        public static Stack<T> RentStack<T>(int sizeHint = 0) => StackPool<T>.Rent(sizeHint);

        /// <summary>Clears and returns a stack.</summary>
        public static void Return<T>(Stack<T> collection) => StackPool<T>.Return(collection);

        /// <summary>Rents an empty linked list.</summary>
        public static LinkedList<T> RentLinkedList<T>(int sizeHint = 0) => LinkedListPool<T>.Rent(sizeHint);

        /// <summary>Clears and returns the linked list, not its nodes.</summary>
        public static void Return<T>(LinkedList<T> collection) => LinkedListPool<T>.Return(collection);
    }
}
