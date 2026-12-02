namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Creates and restores opaque snapshots for the Memento pattern without exposing state to the caretaker.
    /// </summary>
    /// <remarks>
    /// Capturing must not change the originator. Snapshots must remain independent of live state and reusable after
    /// restoration. Exceptions propagate to the caller; for reliable history retries, a failed capture or restore
    /// must leave the originator and its mementos unchanged.
    /// </remarks>
    public interface IOriginator
    {
        /// <summary>
        /// Captures the current state without changing the originator.
        /// </summary>
        /// <returns>A non-null, opaque snapshot that can later be restored by this originator.</returns>
        IMemento CreateMemento();

        /// <summary>
        /// Restores a previously captured state without modifying or consuming the supplied memento.
        /// </summary>
        /// <param name="memento">The snapshot to restore.</param>
        /// <exception cref="System.ArgumentNullException"><paramref name="memento"/> is <see langword="null"/>.</exception>
        /// <exception cref="System.ArgumentException">The memento is not compatible with this originator.</exception>
        void Restore(IMemento memento);
    }
}
