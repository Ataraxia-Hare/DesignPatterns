using System;
using System.Collections.Generic;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A base class for the subject role of the Observer pattern that manages subscriptions and pushes notifications
    /// to observers in attachment order.
    /// </summary>
    /// <remarks>
    /// Derived subjects maintain domain state and call <see cref="Notify"/> after making it consistent. Clients use
    /// <see cref="ISubject{TNotification}"/> to manage subscriptions; observers implement
    /// <see cref="IObserver{TNotification}"/> directly. Attaching never invokes an observer or replays prior state.
    /// <para>
    /// Observers are unique by reference identity. Each notification uses a snapshot of the current registrations:
    /// changes made by callbacks affect later notifications, not the current snapshot. Detaching and reattaching an
    /// observer moves it to the end of future notification order.
    /// </para>
    /// <para>
    /// Delivery is synchronous and passes the original notification to each observer without copying it. The first
    /// exception stops delivery and propagates unchanged; domain state and subscription changes are not rolled back.
    /// Nested notifications are delivered immediately using their own snapshots, so callers must avoid feedback loops.
    /// </para>
    /// <para>
    /// Instances are not thread-safe. Observers are strongly retained until detached or the subject becomes
    /// unreachable, and are never owned or disposed by this class. This API is not <see cref="IObservable{T}"/> and
    /// does not provide completion, error channels or disposable subscriptions.
    /// </para>
    /// </remarks>
    /// <typeparam name="TNotification">The non-null notification type pushed by the subject.</typeparam>
    public abstract class Subject<TNotification> : ISubject<TNotification> where TNotification : notnull
    {
        private readonly List<IObserver<TNotification>> _observers = new List<IObserver<TNotification>>();

        /// <summary>
        /// Gets the current number of registered observer instances, including changes made during callbacks.
        /// </summary>
        public int ObserverCount
        {
            get { return _observers.Count; }
        }

        /// <summary>
        /// Attaches an observer once, by reference identity, without sending a notification.
        /// </summary>
        /// <param name="observer">The observer to retain at the end of the notification order.</param>
        /// <returns>
        /// <see langword="true"/> if the observer was added; <see langword="false"/> if it was already attached.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="observer"/> is <see langword="null"/>.</exception>
        public bool Attach(IObserver<TNotification> observer)
        {
            var validObserver = observer ?? throw new ArgumentNullException(nameof(observer));
            if (IndexOfReference(validObserver) >= 0)
            {
                return false;
            }

            _observers.Add(validObserver);
            return true;
        }

        /// <summary>
        /// Detaches an observer by reference identity without invoking or disposing it.
        /// </summary>
        /// <param name="observer">The exact observer instance to detach.</param>
        /// <returns>
        /// <see langword="true"/> if the observer was removed; <see langword="false"/> if it was not attached.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="observer"/> is <see langword="null"/>.</exception>
        public bool Detach(IObserver<TNotification> observer)
        {
            var validObserver = observer ?? throw new ArgumentNullException(nameof(observer));
            var index = IndexOfReference(validObserver);
            if (index < 0)
            {
                return false;
            }

            _observers.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// Pushes a notification to a snapshot of the registered observers in attachment order.
        /// </summary>
        /// <param name="notification">The original notification to pass to every observer.</param>
        /// <exception cref="ArgumentNullException"><paramref name="notification"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Call this only after domain state is consistent. Callbacks can attach, detach or notify again without
        /// invalidating the snapshot. An observer detached during delivery still receives the current notification
        /// if its turn is reached. The first callback exception aborts the remaining delivery.
        /// </remarks>
        protected void Notify(TNotification notification)
        {
            var validNotification = notification ?? throw new ArgumentNullException(nameof(notification));
            var snapshot = _observers.ToArray();
            foreach (var observer in snapshot)
            {
                observer.Update(validNotification);
            }
        }

        private int IndexOfReference(IObserver<TNotification> observer)
        {
            for (var index = 0; index < _observers.Count; index++)
            {
                if (ReferenceEquals(_observers[index], observer))
                {
                    return index;
                }
            }

            return -1;
        }
    }
}
