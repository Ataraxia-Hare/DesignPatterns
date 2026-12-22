using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
#if NET8_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

namespace DesignPatterns.Pool.Buffers
{
    /// <summary>A growable, contiguous sequence that owns its storage rented from an array pool.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <remarks>
    /// Pooling can reduce allocations and GC pressure but does not eliminate them. Dispose the owner
    /// when finished. After disposal every member declared here except Dispose throws
    /// <see cref="ObjectDisposedException"/>. Instances are not thread-safe; do not reenter during
    /// pool or equality callbacks. Spans and element references are borrowed, not owned: discard them
    /// before structural changes or disposal, which may return their storage to another caller.
    /// </remarks>
    public sealed class PooledArray<T> : IDisposable
    {
        private const int MaxCapacity = 0x7FFFFFC7;
        private readonly ArrayPool<T> _pool;
        private readonly bool _clearArray;
        private T[]? _buffer;
        private int _count;
        private int _capacity;
        private bool _disposed;

        /// <summary>Creates an empty sequence without renting storage from the shared pool.</summary>
        public PooledArray() : this(0) { }

        /// <summary>Creates an empty sequence with the specified logical capacity and return policy.</summary>
        /// <param name="capacity">Initial capacity. Zero defers renting until storage is required.</param>
        /// <param name="clearArray">Request clearing on every return and clear all vacated slots.</param>
        /// <param name="pool">The pool to rent from and return to, or null for the shared pool.</param>
        /// <exception cref="ArgumentOutOfRangeException">The capacity is negative or exceeds the array limit.</exception>
        public PooledArray(int capacity = 0, bool clearArray = false, ArrayPool<T>? pool = null)
        {
            _pool = pool ?? ArrayPool<T>.Shared;
            _clearArray = clearArray;
            ValidateCapacity(capacity);
            if (capacity != 0)
                Resize(capacity);
        }

        /// <summary>Gets the number of valid elements.</summary>
        public int Count
        {
            get
            {
                ThrowIfDisposed();
                return _count;
            }
        }

        /// <summary>Gets the logical capacity, which may be smaller than the physical rental length.</summary>
        public int Capacity
        {
            get
            {
                ThrowIfDisposed();
                return _capacity;
            }
        }

        /// <summary>Gets a writable view of the valid elements, borrowed until structural change or disposal.</summary>
        public Span<T> Span => _buffer.AsSpan(0, Count);

        /// <summary>Gets a read-only view of the valid elements, borrowed until structural change or disposal.</summary>
        public ReadOnlySpan<T> ReadOnlySpan => Span;

        /// <summary>Gets a writable reference borrowed until structural change or disposal.</summary>
        /// <param name="index">Zero-based element index.</param>
        /// <exception cref="ArgumentOutOfRangeException">The index is outside the valid elements.</exception>
        public ref T this[int index]
        {
            get
            {
                ValidateIndex(index);
                return ref _buffer![index];
            }
        }

        /// <summary>Ensures room for at least the specified total number of elements without shrinking.</summary>
        /// <param name="capacity">Minimum logical capacity.</param>
        /// <exception cref="ArgumentOutOfRangeException">The capacity is negative or exceeds the array limit.</exception>
        public void EnsureCapacity(int capacity)
        {
            ThrowIfDisposed();
            ValidateCapacity(capacity);
            if (capacity > _capacity)
                Grow(capacity);
        }

        /// <summary>Reduces logical capacity to Count, returning the rental outright if empty.</summary>
        public void TrimExcess()
        {
            ThrowIfDisposed();
            if (_count == 0)
                Release();
            else if (_count < _capacity)
                Resize(_count);
        }

        /// <summary>Appends one element.</summary>
        /// <param name="item">The value to append.</param>
        public void Add(T item)
        {
            ThrowIfDisposed();
            if (_count == _capacity)
                Grow(_count + 1);
            _buffer![_count++] = item;
        }

        /// <summary>Appends the array contents in order.</summary>
        /// <param name="items">The values to append.</param>
        /// <exception cref="ArgumentNullException">The array is null.</exception>
        public void AddRange(T[] items)
        {
            ThrowIfDisposed();
            var source = items ?? throw new ArgumentNullException(nameof(items));
            AddRange(source.AsSpan());
        }

        /// <summary>Appends a range in order, including a view of this sequence.</summary>
        /// <param name="items">The values to append.</param>
        public void AddRange(ReadOnlySpan<T> items)
        {
            ThrowIfDisposed();
            int required = checked(_count + items.Length);
            if (required > _capacity)
                Grow(required, items);
            else
                items.CopyTo(_buffer.AsSpan(_count, items.Length));
            _count = required;
        }

        /// <summary>Tests membership using the default equality comparer.</summary>
        /// <param name="item">The value to find.</param>
        /// <returns>True if found.</returns>
        public bool Contains(T item) => IndexOf(item) >= 0;

        /// <summary>Finds the first match using the default equality comparer.</summary>
        /// <param name="item">The value to find.</param>
        /// <returns>The zero-based index, or -1 if absent.</returns>
        public int IndexOf(T item) => Find(ReadOnlySpan, item);

        /// <summary>Removes the first matching element and preserves order.</summary>
        /// <param name="item">The value to remove.</param>
        /// <returns>True if a match was removed.</returns>
        public bool Remove(T item)
        {
            int index = IndexOf(item);
            if (index < 0)
                return false;
            RemoveAt(index);
            return true;
        }

        /// <summary>Removes an element and shifts subsequent elements left.</summary>
        /// <param name="index">Zero-based element index.</param>
        /// <exception cref="ArgumentOutOfRangeException">The index is outside the valid elements.</exception>
        public void RemoveAt(int index)
        {
            ValidateIndex(index);
            int last = _count - 1;
            if (index < last)
                Array.Copy(_buffer!, index + 1, _buffer!, index, last - index);
            Truncate(last);
        }

        /// <summary>Removes and returns the last element.</summary>
        /// <returns>The removed value.</returns>
        /// <exception cref="InvalidOperationException">The sequence is empty.</exception>
        public T Pop()
        {
            if (!TryPop(out var item))
                throw new InvalidOperationException("The sequence is empty.");
            return item;
        }

        /// <summary>Attempts to remove the last element.</summary>
        /// <param name="item">The removed value, or the default value when empty.</param>
        /// <returns>False if empty; otherwise true.</returns>
        public bool TryPop([MaybeNullWhen(false)] out T item)
        {
            ThrowIfDisposed();
            if (_count == 0)
            {
                item = default!;
                return false;
            }

            item = _buffer![_count - 1];
            Truncate(_count - 1);
            return true;
        }

        /// <summary>Removes every occurrence of any supplied value, preserving survivor order.</summary>
        /// <param name="items">Values to match by default equality. May be a view of this sequence.</param>
        public void RemoveAll(ReadOnlySpan<T> items)
        {
            ThrowIfDisposed();
            if (_count == 0 || items.IsEmpty)
                return;

            if (!items.Overlaps(ReadOnlySpan))
            {
                Compact(items);
                return;
            }

            // Compaction could overwrite a key before its last match.
            T[] keys = _pool.Rent(items.Length);
            try
            {
                items.CopyTo(keys);
                Compact(keys.AsSpan(0, items.Length));
            }
            finally
            {
                _pool.Return(keys, _clearArray);
            }
        }

        /// <summary>Removes all elements without returning or shrinking the rental.</summary>
        /// <remarks>
        /// Clear and removals reset only vacated slots for reference-containing types or when clearing
        /// is requested. On .NET Standard 2.0 all types are conservatively cleared.
        /// </remarks>
        public void Clear()
        {
            ThrowIfDisposed();
            Truncate(0);
        }

        /// <summary>Returns owned storage once. Repeated calls are safe; other members become unusable.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            Release();
        }

        private void Release()
        {
            T[]? previous = _buffer;
            _buffer = null;
            _capacity = _count = 0;
            if (previous != null)
                _pool.Return(previous, _clearArray);
        }

        private void Grow(int required, ReadOnlySpan<T> append = default)
        {
            if (required > MaxCapacity)
                throw new OverflowException("The sequence would exceed the maximum array length.");
            int doubled = _capacity > MaxCapacity / 2 ? MaxCapacity : _capacity * 2;
            int capacity = Math.Max(required, Math.Max(4, doubled));
            if (_buffer != null && _buffer.Length >= capacity)
            {
                append.CopyTo(_buffer.AsSpan(_count));
                _capacity = capacity;
                return;
            }
            Resize(capacity, append);
        }

        private void Resize(int capacity, ReadOnlySpan<T> append = default)
        {
            T[] replacement = _pool.Rent(capacity);
            try
            {
                var destination = replacement.AsSpan(0, capacity);
                _buffer.AsSpan(0, _count).CopyTo(destination);
                // Consume even aliased input before relinquishing the previous rental.
                append.CopyTo(destination.Slice(_count));
            }
            catch
            {
                _pool.Return(replacement, _clearArray);
                throw;
            }

            T[]? previous = _buffer;
            _buffer = replacement;
            _capacity = capacity;
            if (previous != null)
                _pool.Return(previous, _clearArray);
        }

        private static int Find(ReadOnlySpan<T> values, T item)
        {
            var comparer = EqualityComparer<T>.Default;
            for (int i = 0; i < values.Length; i++)
            {
                if (comparer.Equals(values[i], item))
                    return i;
            }
            return -1;
        }

        private void Compact(ReadOnlySpan<T> items)
        {
            int write = 0;
            for (int read = 0; read < _count; read++)
            {
                if (Find(items, _buffer![read]) >= 0)
                    continue;
                if (write != read)
                    _buffer[write] = _buffer[read];
                write++;
            }
            Truncate(write);
        }

        private void Truncate(int count)
        {
#if NET8_0_OR_GREATER
            bool clear = _clearArray || RuntimeHelpers.IsReferenceOrContainsReferences<T>();
#else
            bool clear = true;
#endif
            if (clear)
                _buffer.AsSpan(count, _count - count).Clear();
            _count = count;
        }

        private static void ValidateCapacity(int capacity)
        {
            if ((uint)capacity > MaxCapacity)
                throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        private void ValidateIndex(int index)
        {
            if ((uint)index >= (uint)Count)
                throw new ArgumentOutOfRangeException(nameof(index));
        }

        private void ThrowIfDisposed()
        {
#if NET8_0_OR_GREATER
            ObjectDisposedException.ThrowIf(_disposed, this);
#else
            if (_disposed)
                throw new ObjectDisposedException(nameof(PooledArray<T>));
#endif
        }
    }
}
