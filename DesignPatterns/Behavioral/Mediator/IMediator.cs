namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// Defines how colleagues report events to a mediator, which coordinates their interaction without making them
    /// depend on each other.
    /// </summary>
    /// <remarks>
    /// A concrete mediator interprets the sender and notification and invokes the appropriate colleagues. This is a
    /// synchronous coordination contract, not a broadcast, subscription or request/response service. Routing,
    /// participant validation and handling of unrecognized notifications belong to the concrete mediator.
    /// Exceptions propagate to the notifying caller.
    /// </remarks>
    /// <typeparam name="TNotification">
    /// The non-null notification type, typically a domain event class or an enumeration shared by the colleagues.
    /// </typeparam>
    public interface IMediator<in TNotification> where TNotification : notnull
    {
        /// <summary>
        /// Coordinates colleagues in response to a notification from the specified sender.
        /// </summary>
        /// <param name="sender">The colleague reporting the event.</param>
        /// <param name="notification">The event to interpret, optionally including its associated data.</param>
        /// <exception cref="System.ArgumentNullException">
        /// <paramref name="sender"/> or <paramref name="notification"/> is <see langword="null"/>.
        /// </exception>
        void Notify(object sender, TNotification notification);
    }
}
