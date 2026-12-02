using System;
using System.Collections.Generic;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Traverses a read-only list in index order or reverse index order using an independent cursor.
    /// </summary>
    /// <typeparam name="T">The type of the elements in the list.</typeparam>
    /// <remarks>
    /// The list is retained, not copied, owned or disposed. Its elements are returned as supplied, including nulls
    /// and duplicates. Read-only access does not imply immutable storage: callers must not modify the underlying list
    /// during traversal. Changes between completed traversals are visible after <see cref="Iterator{T}.Reset"/>.
    /// Each move performs at most one index lookup and the iterator uses constant additional space. The cost of a
    /// move depends on the list's count and indexer implementations. Instances are not thread-safe.
    /// </remarks>
    public sealed class ReadOnlyListIterator<T> : Iterator<T>
    {
        private readonly IReadOnlyList<T> _items;
        private readonly bool _reverse;
        private int _index;

        /// <summary>
        /// Initializes a new instance of the <see cref="ReadOnlyListIterator{T}"/> class before its first element.
        /// </summary>
        /// <param name="items">The list to traverse. Its storage must remain unchanged during traversal.</param>
        /// <param name="reverse">
        /// <see langword="true"/> to visit the last element first; <see langword="false"/> for forward index order.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
        public ReadOnlyListIterator(IReadOnlyList<T> items, bool reverse = false)
        {
            _items = items ?? throw new ArgumentNullException(nameof(items));
            _reverse = reverse;
            ResetCore();
        }

        /// <inheritdoc />
        protected override bool MoveNextCore(out T current)
        {
            var nextIndex = _reverse ? _index - 1 : _index + 1;
            if (_reverse ? nextIndex < 0 : nextIndex >= _items.Count)
            {
                current = default!;
                return false;
            }

            current = _items[nextIndex];
            _index = nextIndex;
            return true;
        }

        /// <inheritdoc />
        protected override void ResetCore()
        {
            _index = _reverse ? _items.Count : -1;
        }
    }
}
