using System;
using System.Collections;
using System.Collections.Generic;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// An aggregate in the Iterator pattern that creates independent cursors without exposing its storage.
    /// </summary>
    /// <typeparam name="T">The type of the elements to traverse.</typeparam>
    /// <remarks>
    /// The standard <see cref="IEnumerable{T}"/> and <see cref="IEnumerator{T}"/> interfaces serve as the aggregate
    /// and iterator contracts. Derived classes choose their storage and traversal order; clients can use either
    /// <see cref="CreateIterator"/> explicitly or <see langword="foreach"/>.
    /// </remarks>
    public abstract class Aggregate<T> : IEnumerable<T>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Aggregate{T}"/> class.
        /// </summary>
        protected Aggregate()
        {
        }

        /// <summary>
        /// Creates an iterator for standard generic enumeration.
        /// </summary>
        /// <returns>The new iterator returned by <see cref="CreateIterator"/>.</returns>
        /// <exception cref="InvalidOperationException"><see cref="CreateIterator"/> returned <see langword="null"/>.</exception>
        public IEnumerator<T> GetEnumerator()
        {
            return CreateIterator() ?? throw new InvalidOperationException("The aggregate returned a null iterator.");
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        /// <summary>
        /// Creates a new iterator positioned before the first element.
        /// </summary>
        /// <returns>A non-null iterator with traversal state independent of every other iterator.</returns>
        /// <remarks>
        /// Implementations must return a fresh iterator for each call. The caller owns and disposes the iterator,
        /// not the aggregate or its elements. Storage mutation and thread-safety policies belong to the derived class.
        /// </remarks>
        public abstract IEnumerator<T> CreateIterator();
    }
}
