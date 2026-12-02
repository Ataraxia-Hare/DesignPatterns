using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A base class for the Mediator pattern that validates notifications before delegating coordination to a
    /// concrete mediator.
    /// </summary>
    /// <remarks>
    /// Derived classes keep the colleague references they need and implement interaction rules in
    /// <see cref="OnNotify"/>. Colleagues report events through <see cref="IMediator{TNotification}"/> rather than
    /// invoking each other. Colleagues can derive from <see cref="Colleague{TNotification}"/> or use the interface
    /// directly.
    /// <para>
    /// Notifications are delivered synchronously, with the original sender and notification instances. This class
    /// does not register, retain, own or dispose either argument. The concrete mediator decides which senders and
    /// notifications it supports and whether it owns any colleagues it creates.
    /// </para>
    /// <para>
    /// Exceptions from coordination propagate unchanged; partial effects are not rolled back. Nested notifications
    /// are delivered immediately, so derived classes must avoid feedback loops. This class holds no mutable state;
    /// thread safety and reentrancy of coordination depend on the concrete mediator and its colleagues.
    /// </para>
    /// </remarks>
    /// <typeparam name="TNotification">The non-null event type understood by the mediator and its colleagues.</typeparam>
    public abstract class Mediator<TNotification> : IMediator<TNotification> where TNotification : notnull
    {
        /// <summary>
        /// Validates the sender and notification, then calls <see cref="OnNotify"/> once to coordinate colleagues.
        /// </summary>
        /// <param name="sender">The colleague reporting the event.</param>
        /// <param name="notification">The event to interpret, optionally including its associated data.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="sender"/> or <paramref name="notification"/> is <see langword="null"/>.
        /// </exception>
        public void Notify(object sender, TNotification notification)
        {
            var validSender = sender ?? throw new ArgumentNullException(nameof(sender));
            var validNotification = notification ?? throw new ArgumentNullException(nameof(notification));

            OnNotify(validSender, validNotification);
        }

        /// <summary>
        /// Interprets an event and invokes the colleagues needed to carry out the interaction.
        /// </summary>
        /// <param name="sender">The original, non-null sender supplied to <see cref="Notify"/>.</param>
        /// <param name="notification">The original, non-null event supplied to <see cref="Notify"/>.</param>
        protected abstract void OnNotify(object sender, TNotification notification);
    }
}
