using System;
using System.Collections;
using System.Collections.Generic;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A base iterator that manages cursor state while derived classes supply the traversal algorithm.
    /// </summary>
    /// <typeparam name="T">The type of the elements to traverse.</typeparam>
    /// <remarks>
    /// Iterators start before the first element. <see cref="Current"/> is valid only after <see cref="MoveNext"/>
    /// returns <see langword="true"/> and until the next move, successful reset or disposal. Completion is sticky:
    /// subsequent moves return <see langword="false"/> without invoking the traversal algorithm again.
    /// <para>
    /// Instances are not thread-safe. Traversal, reset and disposal hooks must not reenter the same iterator.
    /// Exceptions from hooks propagate unchanged; the base class cannot roll back changes made by a failing hook.
    /// </para>
    /// </remarks>
    public abstract class Iterator<T> : IEnumerator<T>
    {
        private T _current = default!;
        private CursorState _state;

        /// <summary>
        /// Initializes a new instance of the <see cref="Iterator{T}"/> class before the first element.
        /// </summary>
        protected Iterator()
        {
        }

        /// <summary>
        /// Gets the element at the current cursor position.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// The iterator has not advanced successfully, has completed, or its last move failed.
        /// </exception>
        /// <exception cref="ObjectDisposedException">This iterator has been disposed.</exception>
        public T Current
        {
            get
            {
                ThrowIfDisposed();
                if (_state != CursorState.Active)
                {
                    throw new InvalidOperationException("The iterator is not positioned on an element.");
                }

                return _current;
            }
        }

        object? IEnumerator.Current
        {
            get { return Current; }
        }

        /// <summary>
        /// Advances to the next element, invalidating the previous current element before traversal begins.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if an element is available; <see langword="false"/> if traversal has completed.
        /// </returns>
        /// <exception cref="ObjectDisposedException">This iterator has been disposed.</exception>
        /// <remarks>
        /// A failed move leaves <see cref="Current"/> invalid. Whether traversal can be retried after a failure depends
        /// on the derived algorithm.
        /// </remarks>
        public bool MoveNext()
        {
            ThrowIfDisposed();
            if (_state == CursorState.Completed)
            {
                return false;
            }

            _state = CursorState.BeforeFirst;
            _current = default!;
            if (!MoveNextCore(out var current))
            {
                _state = CursorState.Completed;
                return false;
            }

            _current = current;
            _state = CursorState.Active;
            return true;
        }

        /// <summary>
        /// Returns the iterator to its initial position if the derived algorithm supports resetting.
        /// </summary>
        /// <exception cref="NotSupportedException">The derived algorithm does not support resetting.</exception>
        /// <exception cref="ObjectDisposedException">This iterator has been disposed.</exception>
        /// <remarks>
        /// Cursor state changes only after <see cref="ResetCore"/> succeeds. A failing reset hook is responsible
        /// for leaving its own traversal state unchanged.
        /// </remarks>
        public void Reset()
        {
            ThrowIfDisposed();
            ResetCore();
            _current = default!;
            _state = CursorState.BeforeFirst;
        }

        /// <summary>
        /// Invalidates the cursor and releases iterator-owned resources once.
        /// </summary>
        /// <remarks>
        /// Disposal is terminal, even if the disposal hook throws. Later calls do nothing. Reaching the end does
        /// not dispose the iterator automatically; use a <see langword="using"/> statement or <see langword="foreach"/>.
        /// </remarks>
        public void Dispose()
        {
            if (_state == CursorState.Disposed)
            {
                return;
            }

            _state = CursorState.Disposed;
            _current = default!;
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Finds the next element in the traversal.
        /// </summary>
        /// <param name="current">
        /// The next element when this method returns <see langword="true"/>; otherwise, an ignored value.
        /// </param>
        /// <returns><see langword="true"/> if an element was found; otherwise, <see langword="false"/>.</returns>
        protected abstract bool MoveNextCore(out T current);

        /// <summary>
        /// Resets the traversal algorithm. The default implementation does not support resetting.
        /// </summary>
        /// <exception cref="NotSupportedException">Resetting is not supported by the default implementation.</exception>
        protected virtual void ResetCore()
        {
            throw new NotSupportedException("This iterator does not support resetting.");
        }

        /// <summary>
        /// Releases resources owned by the derived iterator. The default implementation has nothing to release.
        /// </summary>
        /// <param name="disposing">
        /// <see langword="true"/> for explicit disposal; <see langword="false"/> when called by a derived finalizer,
        /// which must release only unmanaged resources.
        /// </param>
        /// <remarks>
        /// Overrides must call the base implementation. The aggregate and its elements are not owned by the iterator.
        /// </remarks>
        protected virtual void Dispose(bool disposing)
        {
        }

        private void ThrowIfDisposed()
        {
#if NET8_0_OR_GREATER
            ObjectDisposedException.ThrowIf(_state == CursorState.Disposed, this);
#else
            if (_state == CursorState.Disposed)
            {
                throw new ObjectDisposedException(GetType().FullName);
            }
#endif
        }

        private enum CursorState
        {
            BeforeFirst,
            Active,
            Completed,
            Disposed,
        }
    }
}
