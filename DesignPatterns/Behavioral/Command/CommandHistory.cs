using System;
using System.Collections.Generic;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// An invoker that executes reversible commands and keeps undo and redo history in last-in, first-out order.
    /// </summary>
    /// <remarks>
    /// A successful <see cref="Execute"/> records the command and discards the redo branch. <see cref="Undo"/>
    /// reverses the latest command; <see cref="Redo"/> executes the latest undone command again. History changes only
    /// after a command returns successfully, so a failed operation leaves both history stacks unchanged.
    /// <para>
    /// The history stores command instances, not copies or receiver snapshots, and never owns or disposes them.
    /// Use a fresh instance for each request unless the command supports multiple outstanding executions. Commands
    /// and their receivers must not be changed outside this history in a way that invalidates their undo state.
    /// Exceptions propagate unchanged; partial changes made by a failing command cannot be rolled back by the history.
    /// </para>
    /// <para>
    /// Instances are not thread-safe. Commands must not call mutating members of the same history while executing or
    /// undoing; such reentrant calls throw <see cref="InvalidOperationException"/>. Read-only properties are available
    /// during callbacks and describe the history before the current operation has been recorded.
    /// </para>
    /// </remarks>
    public sealed class CommandHistory
    {
        private readonly Stack<IUndoableCommand> _redoCommands = new Stack<IUndoableCommand>();
        private readonly Stack<IUndoableCommand> _undoCommands = new Stack<IUndoableCommand>();
        private bool _isExecuting;

        /// <summary>
        /// Gets the number of successfully executed commands that can be undone.
        /// </summary>
        public int UndoCount
        {
            get { return _undoCommands.Count; }
        }

        /// <summary>
        /// Gets the number of undone commands that can be redone.
        /// </summary>
        public int RedoCount
        {
            get { return _redoCommands.Count; }
        }

        /// <summary>
        /// Gets a value indicating whether there is a command to undo.
        /// </summary>
        public bool CanUndo
        {
            get { return UndoCount > 0; }
        }

        /// <summary>
        /// Gets a value indicating whether there is a command to redo.
        /// </summary>
        public bool CanRedo
        {
            get { return RedoCount > 0; }
        }

        /// <summary>
        /// Executes a command, records it for undo and clears the redo history only after execution succeeds.
        /// </summary>
        /// <param name="command">The reversible command to execute and retain in history.</param>
        /// <exception cref="ArgumentNullException"><paramref name="command"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">A command is already executing or undoing in this history.</exception>
        public void Execute(IUndoableCommand command)
        {
            var validCommand = command ?? throw new ArgumentNullException(nameof(command));
            EnsureNotExecuting();

            _isExecuting = true;
            try
            {
                validCommand.Execute();
                _undoCommands.Push(validCommand);
                _redoCommands.Clear();
            }
            finally
            {
                _isExecuting = false;
            }
        }

        /// <summary>
        /// Undoes the most recently executed command and moves it to the redo history after undo succeeds.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// There is no command to undo, or a command is already executing or undoing in this history.
        /// </exception>
        public void Undo()
        {
            EnsureNotExecuting();
            if (!CanUndo)
            {
                throw new InvalidOperationException("There is no command to undo.");
            }

            _isExecuting = true;
            try
            {
                var command = _undoCommands.Peek();
                command.Undo();
                _undoCommands.Pop();
                _redoCommands.Push(command);
            }
            finally
            {
                _isExecuting = false;
            }
        }

        /// <summary>
        /// Executes the most recently undone command again and moves it to the undo history after execution succeeds.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// There is no command to redo, or a command is already executing or undoing in this history.
        /// </exception>
        public void Redo()
        {
            EnsureNotExecuting();
            if (!CanRedo)
            {
                throw new InvalidOperationException("There is no command to redo.");
            }

            _isExecuting = true;
            try
            {
                var command = _redoCommands.Peek();
                command.Execute();
                _redoCommands.Pop();
                _undoCommands.Push(command);
            }
            finally
            {
                _isExecuting = false;
            }
        }

        /// <summary>
        /// Forgets all undo and redo commands without executing or undoing them. Receiver state is not changed.
        /// </summary>
        /// <exception cref="InvalidOperationException">A command is already executing or undoing in this history.</exception>
        public void Clear()
        {
            EnsureNotExecuting();
            _undoCommands.Clear();
            _redoCommands.Clear();
        }

        private void EnsureNotExecuting()
        {
            if (_isExecuting)
            {
                throw new InvalidOperationException(
                    "Command history cannot be changed while a command is executing or undoing.");
            }
        }
    }
}
