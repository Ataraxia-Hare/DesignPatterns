namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Defines how clients attach and detach observers without knowing a concrete subject.
    /// </summary>
    /// <remarks>
    /// Registrations are unique by reference identity, not observer equality. Attaching does not send an initial
    /// notification. Subjects retain their observers until detached and never own or dispose them.
    /// </remarks>
    /// <typeparam name="TNotification">The non-null notification type pushed to registered observers.</typeparam>
    public interface ISubject<TNotification> where TNotification : notnull
    {
        /// <summary>
        /// Gets the number of registered observer instances.
        /// </summary>
        int ObserverCount { get; }

        /// <summary>
        /// Registers an observer at the end of the notification order unless the same instance is already attached.
        /// </summary>
        /// <param name="observer">The observer to retain for future notifications.</param>
        /// <returns>
        /// <see langword="true"/> if the observer was added; <see langword="false"/> if it was already attached.
        /// </returns>
        /// <exception cref="System.ArgumentNullException"><paramref name="observer"/> is <see langword="null"/>.</exception>
        bool Attach(IObserver<TNotification> observer);

        /// <summary>
        /// Removes a registered observer by reference identity without invoking or disposing it.
        /// </summary>
        /// <param name="observer">The exact observer instance to detach.</param>
        /// <returns>
        /// <see langword="true"/> if the observer was removed; <see langword="false"/> if it was not attached.
        /// </returns>
        /// <exception cref="System.ArgumentNullException"><paramref name="observer"/> is <see langword="null"/>.</exception>
        bool Detach(IObserver<TNotification> observer);
    }
}
