using System;
using System.Collections.Generic;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A caretaker that retains opaque snapshots for one originator and manages undo and redo history.
    /// </summary>
    /// <remarks>
    /// Call <see cref="Save"/> immediately before each edit to record the state to undo to and discard the redo
    /// branch. Undo and redo capture the current state for the opposite stack before restoring the target snapshot.
    /// History changes only after capture and restoration return successfully.
    /// <para>
    /// Save records a checkpoint even if the state has not changed; the caretaker never inspects or compares state.
    /// Edits are performed by the caller, not by this class. If an edit fails after a successful save, its checkpoint
    /// is still recorded and the redo branch has already been discarded.
    /// </para>
    /// <para>
    /// Exceptions propagate unchanged. The history cannot roll back partial effects of a failing originator, which
    /// must leave its state and snapshots unchanged on failure for reliable retries. Snapshots are stored as supplied,
    /// without copying or disposing them. History is unbounded and retains snapshots until discarded or cleared.
    /// </para>
    /// <para>
    /// Instances are not thread-safe. Originator callbacks must not call mutating members of the same history;
    /// such reentrant calls throw <see cref="InvalidOperationException"/>. Read-only properties remain available
    /// during callbacks and describe the history before the active operation is recorded.
    /// </para>
    /// </remarks>
    public sealed class MementoHistory
    {
        private readonly IOriginator _originator;
        private readonly Stack<IMemento> _redoMementos = new Stack<IMemento>();
        private readonly Stack<IMemento> _undoMementos = new Stack<IMemento>();
        private bool _isChanging;

        /// <summary>
        /// Initializes an empty history for the specified originator without capturing or restoring any state.
        /// </summary>
        /// <param name="originator">The originator used for every capture and restoration.</param>
        /// <exception cref="ArgumentNullException"><paramref name="originator"/> is <see langword="null"/>.</exception>
        public MementoHistory(IOriginator originator)
        {
            _originator = originator ?? throw new ArgumentNullException(nameof(originator));
        }

        /// <summary>
        /// Gets the number of saved states that can be restored by undo.
        /// </summary>
        public int UndoCount
        {
            get { return _undoMementos.Count; }
        }

        /// <summary>
        /// Gets the number of undone states that can be restored by redo.
        /// </summary>
        public int RedoCount
        {
            get { return _redoMementos.Count; }
        }

        /// <summary>
        /// Gets a value indicating whether there is a saved state to undo to.
        /// </summary>
        public bool CanUndo
        {
            get { return UndoCount > 0; }
        }

        /// <summary>
        /// Gets a value indicating whether there is an undone state to redo to.
        /// </summary>
        public bool CanRedo
        {
            get { return RedoCount > 0; }
        }

        /// <summary>
        /// Captures the current state for undo and clears redo history only after capture succeeds.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// A history operation is in progress, or the originator returns a null memento.
        /// </exception>
        public void Save()
        {
            EnsureNotChanging();
            _isChanging = true;
            try
            {
                var memento = CaptureMemento();
                _undoMementos.Push(memento);
                _redoMementos.Clear();
            }
            finally
            {
                _isChanging = false;
            }
        }

        /// <summary>
        /// Restores the latest saved state and retains the current state for redo after restoration succeeds.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// There is no state to undo to, a history operation is in progress, or the originator returns a null memento.
        /// </exception>
        public void Undo()
        {
            EnsureNotChanging();
            if (!CanUndo)
            {
                throw new InvalidOperationException("There is no saved state to undo to.");
            }

            Restore(_undoMementos, _redoMementos);
        }

        /// <summary>
        /// Restores the latest undone state and retains the current state for undo after restoration succeeds.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// There is no state to redo to, a history operation is in progress, or the originator returns a null memento.
        /// </exception>
        public void Redo()
        {
            EnsureNotChanging();
            if (!CanRedo)
            {
                throw new InvalidOperationException("There is no undone state to redo to.");
            }

            Restore(_redoMementos, _undoMementos);
        }

        /// <summary>
        /// Forgets all undo and redo snapshots without capturing, restoring or changing the originator's state.
        /// </summary>
        /// <exception cref="InvalidOperationException">A history operation is in progress.</exception>
        public void Clear()
        {
            EnsureNotChanging();
            _undoMementos.Clear();
            _redoMementos.Clear();
        }

        private void Restore(Stack<IMemento> source, Stack<IMemento> destination)
        {
            _isChanging = true;
            try
            {
                var current = CaptureMemento();
                _originator.Restore(source.Peek());
                source.Pop();
                destination.Push(current);
            }
            finally
            {
                _isChanging = false;
            }
        }

        private IMemento CaptureMemento()
        {
            return _originator.CreateMemento()
                   ?? throw new InvalidOperationException("The originator returned a null memento.");
        }

        private void EnsureNotChanging()
        {
            if (_isChanging)
            {
                throw new InvalidOperationException(
                    "Memento history cannot be changed while a snapshot is being captured or restored.");
            }
        }
    }
}
