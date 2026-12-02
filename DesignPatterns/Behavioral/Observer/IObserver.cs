namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Defines the observer role that receives pushed notifications from a subject without coupling the subject to
    /// concrete observers.
    /// </summary>
    /// <remarks>
    /// Delivery is synchronous. Exceptions propagate to the notifying caller. This is the classic Observer pattern,
    /// not <see cref="System.IObserver{T}"/>: it has no stream completion or error callbacks.
    /// </remarks>
    /// <typeparam name="TNotification">The non-null notification type accepted by this observer.</typeparam>
    public interface IObserver<in TNotification> where TNotification : notnull
    {
        /// <summary>
        /// Reacts to a notification pushed by a subject.
        /// </summary>
        /// <param name="notification">The notification, optionally including the subject's changed state.</param>
        /// <exception cref="System.ArgumentNullException">
        /// <paramref name="notification"/> is <see langword="null"/>.
        /// </exception>
        void Update(TNotification notification);
    }
}
