using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A Memento originator that hides captured state in a private snapshot and restricts restoration to its creator.
    /// </summary>
    /// <remarks>
    /// Derived classes define the state representation and implement capture and restoration. The base class never
    /// copies, interprets or disposes that state. Immutable state can be retained as-is; mutable state must be copied
    /// both when captured and when restored, so later edits cannot change a retained snapshot.
    /// <para>
    /// Snapshots are reusable and belong to the exact instance that created them, even when two originators have the
    /// same runtime type and state. Invalid mementos are rejected before invoking <see cref="RestoreState"/>.
    /// Exceptions from the hooks propagate unchanged; partial changes made by a failing hook cannot be rolled back.
    /// </para>
    /// <para>
    /// This class performs no synchronization. Thread safety and atomic restoration are responsibilities of the
    /// derived class. Capture and restore hooks must not recursively capture or restore the same originator.
    /// </para>
    /// </remarks>
    /// <typeparam name="TState">The private state representation, which may include a nullable value.</typeparam>
    public abstract class Originator<TState> : IOriginator
    {
        private readonly object _owner = new object();

        /// <summary>
        /// Initializes a new instance of the <see cref="Originator{TState}"/> class without capturing state.
        /// </summary>
        protected Originator()
        {
        }

        /// <inheritdoc />
        public IMemento CreateMemento()
        {
            return new Snapshot(_owner, CaptureState());
        }

        /// <inheritdoc />
        public void Restore(IMemento memento)
        {
            var validMemento = memento ?? throw new ArgumentNullException(nameof(memento));
            if (!(validMemento is Snapshot snapshot) || !ReferenceEquals(snapshot.Owner, _owner))
            {
                throw new ArgumentException("The memento was not created by this originator.", nameof(memento));
            }

            RestoreState(snapshot.State);
        }

        /// <summary>
        /// Captures a state representation that remains independent of later changes to the originator.
        /// </summary>
        /// <returns>The captured state, using immutable values or independent copies of mutable data.</returns>
        /// <remarks>
        /// This hook must not modify the originator or any existing snapshot, including when it throws.
        /// </remarks>
        protected abstract TState CaptureState();

        /// <summary>
        /// Restores captured state without modifying it or retaining mutable references that later edits can change.
        /// </summary>
        /// <param name="state">The state previously returned by <see cref="CaptureState"/>.</param>
        /// <remarks>
        /// Copy mutable data before using it as live state. For reliable retries, validate and prepare replacement
        /// state before changing the originator so a failure leaves the originator and snapshot unchanged.
        /// </remarks>
        protected abstract void RestoreState(TState state);

        private sealed class Snapshot : IMemento
        {
            public Snapshot(object owner, TState state)
            {
                Owner = owner;
                State = state;
            }

            public object Owner { get; }

            public TState State { get; }
        }
    }
}
