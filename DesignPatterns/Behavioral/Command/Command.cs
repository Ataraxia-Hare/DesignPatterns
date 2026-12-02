using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A generic base class for the Command pattern that stores the receiver of an encapsulated request. Derived
    /// classes capture any request arguments and implement <see cref="Execute"/> by calling <see cref="Receiver"/>.
    /// </summary>
    /// <remarks>
    /// Constructing a command does not execute it. The receiver is stored as supplied, is never copied or replaced,
    /// and is not owned or disposed by this class. Multiple commands can share one receiver.
    /// <para>
    /// This class holds no mutable state; whether a command can be executed repeatedly or concurrently depends on the
    /// derived class and its receiver. A reversible command can also implement <see cref="IUndoableCommand"/> and be
    /// executed through <see cref="CommandHistory"/>.
    /// </para>
    /// </remarks>
    /// <typeparam name="TReceiver">
    /// The receiver type, typically an interface or abstract class declaring the operations used by concrete commands.
    /// </typeparam>
    public abstract class Command<TReceiver> : ICommand where TReceiver : class
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Command{TReceiver}"/> class with the specified receiver,
        /// without executing the request.
        /// </summary>
        /// <param name="receiver">The receiver that performs the underlying work.</param>
        /// <exception cref="ArgumentNullException"><paramref name="receiver"/> is <see langword="null"/>.</exception>
        protected Command(TReceiver receiver)
        {
            Receiver = receiver ?? throw new ArgumentNullException(nameof(receiver));
        }

        /// <summary>
        /// Gets the receiver supplied to the constructor. It is never <see langword="null"/> and does not change
        /// during the lifetime of the command.
        /// </summary>
        protected TReceiver Receiver { get; }

        /// <inheritdoc />
        public abstract void Execute();
    }
}
