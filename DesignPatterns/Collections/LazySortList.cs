using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace DesignPatterns.Collections
{
    /// <summary>
    /// Stores items in a single list and defers sorting until an operation needs ordered data.
    /// </summary>
    /// <typeparam name="T">The type of item to store.</typeparam>
    /// <remarks>
    /// All positions refer to sorted order. Appending items and removing by value never require sorting.
    /// Sorting is in place and unstable: duplicates are retained, but equal keys may change relative order.
    /// Keep sort keys and comparer behavior fixed while items are stored. Comparers must not reenter the list.
    /// This class is not thread-safe; even reads can reorder the list.
    /// </remarks>
    [SuppressMessage("Naming", "CA1710", Justification = "The List suffix reflects indexed access via IReadOnlyList<T>.")]
    public sealed class LazySortList<T> : IReadOnlyList<T>, ICollection<T>
    {
        private readonly List<T> _items = new List<T>();
        private IComparer<T> _comparer;

        /// <summary>Creates an empty list using the default comparer.</summary>
        public LazySortList() : this(null)
        {
        }

        /// <summary>Creates an empty list with the specified ordering.</summary>
        /// <param name="comparer">The ordering to use, or <see langword="null"/> for the default comparer.</param>
        public LazySortList(IComparer<T>? comparer)
        {
            _comparer = comparer ?? Comparer<T>.Default;
        }

        /// <summary>Gets the number of items without sorting.</summary>
        public int Count => _items.Count;

        /// <summary>Gets whether this collection is read-only. Always returns <see langword="false"/>.</summary>
        public bool IsReadOnly => false;

        /// <summary>Gets or sets the number of items the list can hold without resizing. Does not sort.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The new capacity is less than <see cref="Count"/>.</exception>
        public int Capacity
        {
            get => _items.Capacity;
            set => _items.Capacity = value;
        }

        /// <summary>
        /// Gets whether the order is known to be correct without checking or sorting the items.
        /// Empty lists and lists with one item are always sorted.
        /// </summary>
        public bool IsSorted { get; private set; } = true;

        /// <summary>
        /// Gets or replaces the item at a sorted position. Both accessors sort first if necessary.
        /// Replacement invalidates the order of a multi-item list; the new item may move on the next read.
        /// </summary>
        /// <param name="index">The zero-based sorted position.</param>
        /// <exception cref="ArgumentOutOfRangeException">The position is outside the list.</exception>
        public T this[int index]
        {
            get
            {
                PrepareIndex(index);
                return _items[index];
            }
            set
            {
                PrepareIndex(index);
                _items[index] = value;
                IsSorted = Count < 2;
            }
        }

        /// <summary>Appends an item without sorting, invalidating the order if there are now multiple items.</summary>
        /// <param name="item">The item to append.</param>
        public void Add(T item)
        {
            _items.Add(item);
            IsSorted = Count < 2;
        }

        /// <summary>Appends items without sorting, with the same invalidation rules as <see cref="Add"/>.</summary>
        /// <param name="collection">The items to append. Passing this list duplicates its contents.</param>
        /// <remarks>If enumeration fails, items already appended remain in the list.</remarks>
        /// <exception cref="ArgumentNullException"><paramref name="collection"/> is <see langword="null"/>.</exception>
        public void AddRange(IEnumerable<T> collection)
        {
            var source = collection ?? throw new ArgumentNullException(nameof(collection));
            if (ReferenceEquals(source, this))
            {
                source = _items;
            }

            if (source is ICollection<T>)
            {
                var previousCount = Count;
                _items.AddRange(source);
                if (Count != previousCount)
                {
                    IsSorted = Count < 2;
                }

                return;
            }

            foreach (var item in source)
            {
                Add(item);
            }
        }

        /// <summary>Removes the first match in storage order using default equality, without sorting.</summary>
        /// <param name="item">The value to remove.</param>
        /// <returns>Whether an item was removed. Removal preserves any known order.</returns>
        public bool Remove(T item)
        {
            var removed = _items.Remove(item);
            IsSorted = IsSorted || Count < 2;
            return removed;
        }

        /// <summary>Sorts if necessary, then removes the item at the specified sorted position.</summary>
        /// <param name="index">The zero-based sorted position.</param>
        /// <exception cref="ArgumentOutOfRangeException">The position is outside the list.</exception>
        public void RemoveAt(int index)
        {
            PrepareIndex(index);
            _items.RemoveAt(index);
        }

        /// <summary>Removes all items without sorting and retains the capacity and comparer.</summary>
        public void Clear()
        {
            _items.Clear();
            IsSorted = true;
        }

        /// <summary>Checks for a value using default equality without sorting.</summary>
        /// <param name="item">The value to find.</param>
        /// <returns>Whether a match exists.</returns>
        public bool Contains(T item) => _items.Contains(item);

        /// <summary>Sorts if necessary, then copies the items in enumeration order.</summary>
        /// <param name="array">The destination array.</param>
        /// <param name="arrayIndex">The zero-based position at which to start writing.</param>
        /// <exception cref="ArgumentNullException"><paramref name="array"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="arrayIndex"/> is negative.</exception>
        /// <exception cref="ArgumentException">The remaining destination space is insufficient.</exception>
        public void CopyTo(T[] array, int arrayIndex)
        {
            var destination = array ?? throw new ArgumentNullException(nameof(array));
#if NET8_0_OR_GREATER
            ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
#else
            if (arrayIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            }
#endif

            if (destination.Length - arrayIndex < Count)
            {
                throw new ArgumentException("The destination array is too small.", nameof(array));
            }

            EnsureSorted();
            _items.CopyTo(destination, arrayIndex);
        }

        /// <summary>Sorts if necessary and finds the first match using default equality.</summary>
        /// <param name="item">The value to find.</param>
        /// <returns>The zero-based sorted position, or -1 if there is no match.</returns>
        public int IndexOf(T item)
        {
            EnsureSorted();
            return _items.IndexOf(item);
        }

        /// <summary>Ensures the current ordering, just like <see cref="EnsureSorted"/>.</summary>
        public void Sort() => EnsureSorted();

        /// <summary>Sets the ordering for this and future sorts and ensures the list is sorted.</summary>
        /// <param name="comparer">The comparer to retain, or <see langword="null"/> to restore default ordering.</param>
        /// <remarks>A different comparer instance invalidates the order even if the items have not changed.</remarks>
        public void Sort(IComparer<T>? comparer)
        {
            var next = comparer ?? Comparer<T>.Default;
            if (!ReferenceEquals(next, _comparer))
            {
                _comparer = next;
                IsSorted = Count < 2;
            }

            EnsureSorted();
        }

        /// <summary>Sorts in place only if the order is unknown. Otherwise this is a constant-time operation.</summary>
        /// <remarks>
        /// If comparison fails, the current comparer is retained and the list stays marked unsorted.
        /// As with <see cref="List{T}.Sort(IComparer{T})"/>, changes made before failure are not rolled back.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Items could not be compared.</exception>
        /// <exception cref="ArgumentException">The comparer is inconsistent.</exception>
        public void EnsureSorted()
        {
            if (!IsSorted)
            {
                _items.Sort(_comparer);
                IsSorted = true;
            }
        }

        /// <summary>Sorts if necessary before returning an enumerator, not on its first move.</summary>
        /// <returns>A value-type enumerator over the sorted items.</returns>
        /// <remarks>
        /// Modifying items or actually reordering the list invalidates active enumerators. A no-op sort does not.
        /// Discard active enumerators after a failed sort.
        /// </remarks>
        public List<T>.Enumerator GetEnumerator()
        {
            EnsureSorted();
            return _items.GetEnumerator();
        }

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private void PrepareIndex(int index)
        {
            if ((uint)index >= (uint)Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            EnsureSorted();
        }
    }
}
