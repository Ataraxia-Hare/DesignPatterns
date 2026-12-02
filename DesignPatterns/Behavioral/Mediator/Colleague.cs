using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A base class for a colleague that reports events to a mediator instead of knowing the other colleagues.
    /// </summary>
    /// <remarks>
    /// The mediator is fixed at construction and is never notified during construction. Derived classes expose
    /// domain operations, maintain their own state and call <see cref="Notify"/> when coordination is needed.
    /// The supplied mediator is not owned, copied or disposed by this class.
    /// <para>
    /// Reporting is synchronous and passes this colleague as the sender. Exceptions propagate unchanged and local
    /// state changes are not rolled back. This class holds no mutable state; thread safety and notification cycles
    /// are responsibilities of the concrete colleague and mediator.
    /// </para>
    /// </remarks>
    /// <typeparam name="TNotification">The non-null event type understood by the mediator.</typeparam>
    public abstract class Colleague<TNotification> where TNotification : notnull
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Colleague{TNotification}"/> class bound to a mediator.
        /// </summary>
        /// <param name="mediator">The mediator that coordinates this colleague's interactions.</param>
        /// <exception cref="ArgumentNullException"><paramref name="mediator"/> is <see langword="null"/>.</exception>
        protected Colleague(IMediator<TNotification> mediator)
        {
            Mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        }

        /// <summary>
        /// Gets the original mediator. It is never <see langword="null"/> and does not change during this
        /// colleague's lifetime.
        /// </summary>
        protected IMediator<TNotification> Mediator { get; }

        /// <summary>
        /// Reports an event to <see cref="Mediator"/> with this colleague as its sender.
        /// </summary>
        /// <param name="notification">The event to report, optionally including its associated data.</param>
        /// <exception cref="ArgumentNullException"><paramref name="notification"/> is <see langword="null"/>.</exception>
        protected void Notify(TNotification notification)
        {
            var validNotification = notification ?? throw new ArgumentNullException(nameof(notification));

            Mediator.Notify(this, validNotification);
        }
    }
}
