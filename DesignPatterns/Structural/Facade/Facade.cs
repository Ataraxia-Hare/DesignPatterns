using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A base class for the Facade pattern. A facade offers clients a simple, higher-level interface to a set of
    /// subsystem classes, so that clients do not need to know which classes the subsystem consists of, how they depend
    /// on each other, or in which order they must be used. This class manages the subsystem objects of its derived
    /// facades: it creates them lazily, shares them, and disposes the ones that it created together with the facade.
    /// </summary>
    /// <remarks>
    /// Every derived class is the facade of one subsystem. It declares the operations that clients use, such as
    /// <c>PlaceOrder</c> or <c>WatchMovie</c>, as ordinary public methods and implements each of them by coordinating
    /// the subsystem objects that it obtains through <see cref="Get{TSubsystem}"/>. The operations are not part of this
    /// class because they depend on the subsystem. The derived class registers the way to obtain each subsystem object,
    /// typically in its constructor, using the type that the facade works with, such as a class or an interface, as the
    /// key. Clients depend only on the facade, so the subsystem can change without affecting them, while the subsystem
    /// classes remain available to the clients that need more control than the facade offers.
    /// <para>
    /// A creator that is registered with <see cref="Register{TSubsystem}(Func{TSubsystem})"/> runs the first time its
    /// subsystem object is requested, and every later request returns the same object, so the facade only creates the
    /// parts of the subsystem that its clients actually use. A creator may call <see cref="Get{TSubsystem}"/> to obtain
    /// the subsystem objects that the new object depends on.
    /// </para>
    /// <para>
    /// The facade owns the objects that its creators return. When the facade is disposed, it disposes those that
    /// implement <see cref="IDisposable"/> in the reverse order in which they were created, so an object is disposed
    /// before the objects that it depends on. An existing object that is registered with
    /// <see cref="Register{TSubsystem}(TSubsystem)"/> is never disposed by the facade, because its lifetime remains the
    /// responsibility of the caller that created it.
    /// </para>
    /// <para>
    /// All members are thread-safe. Creators run one at a time, while the facade is locked, so a creator runs at most
    /// once even when several threads request its subsystem object at the same time: the other threads wait and receive
    /// the same object. For the same reason, a creator must not wait for another thread that uses the same facade. Do
    /// not dispose a facade while other threads are still using it. The subsystem objects themselves must be
    /// thread-safe if the operations of a derived class are called concurrently.
    /// </para>
    /// </remarks>
    public abstract class Facade : IDisposable
    {
        private readonly object _gate = new object();

        private readonly List<IDisposable> _ownedSubsystems = new List<IDisposable>();
        private readonly List<object> _registeredInstances = new List<object>();

        private readonly ConcurrentDictionary<Type, Registration> _registrations =
            new ConcurrentDictionary<Type, Registration>();

        private volatile bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="Facade"/> class.
        /// </summary>
        protected Facade()
        {
        }

        /// <summary>
        /// Gets a value indicating whether this facade has been disposed.
        /// </summary>
        public bool IsDisposed
        {
            get { return _disposed; }
        }

        /// <summary>
        /// Disposes the subsystem objects that this facade created. Calling this method more than once has no effect.
        /// </summary>
        /// <exception cref="AggregateException">
        /// One or more subsystem objects threw an exception while they were being disposed.
        /// </exception>
        /// <remarks>
        /// See <see cref="Dispose(bool)"/> for the details.
        /// </remarks>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Registers the creator that builds the subsystem object of the specified type, on first request.
        /// </summary>
        /// <typeparam name="TSubsystem">
        /// The subsystem type that the facade requests through <see cref="Get{TSubsystem}"/>.
        /// </typeparam>
        /// <param name="creator">
        /// A delegate that is invoked when <see cref="Get{TSubsystem}"/> is called for the first time for
        /// <typeparamref name="TSubsystem"/>, and never again once it has returned an object. It may call
        /// <see cref="Get{TSubsystem}"/> to obtain the subsystem objects that the new object depends on. The facade
        /// owns the object that it returns and disposes it with the facade if it implements <see cref="IDisposable"/>.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="creator"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// A subsystem is already registered for <typeparamref name="TSubsystem"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">This facade has been disposed.</exception>
        /// <remarks>
        /// Call this method from the constructor of the derived class and specify <typeparamref name="TSubsystem"/>
        /// explicitly when the facade should work with an abstraction, for example
        /// <c>Register&lt;IProjector&gt;(() =&gt; new LaserProjector())</c>. If the type argument is inferred from the
        /// delegate instead, the creator is registered under the concrete type and requests for the abstraction fail.
        /// To make the facade own an object that already exists, return it from the creator.
        /// </remarks>
        protected void Register<TSubsystem>(Func<TSubsystem> creator) where TSubsystem : class
        {
            var validCreator = creator ?? throw new ArgumentNullException(nameof(creator));

            AddRegistration(typeof(TSubsystem), new Registration(validCreator), null);
        }

        /// <summary>
        /// Registers an existing subsystem object of the specified type.
        /// </summary>
        /// <typeparam name="TSubsystem">
        /// The subsystem type that the facade requests through <see cref="Get{TSubsystem}"/>.
        /// </typeparam>
        /// <param name="subsystem">
        /// The subsystem object that <see cref="Get{TSubsystem}"/> returns for <typeparamref name="TSubsystem"/>. The
        /// facade does not own it and never disposes it, even when it implements <see cref="IDisposable"/>, so it can
        /// be shared with other facades and with code outside the facade.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="subsystem"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// A subsystem is already registered for <typeparamref name="TSubsystem"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">This facade has been disposed.</exception>
        /// <remarks>
        /// The subsystem object is registered under <typeparamref name="TSubsystem"/>, which the compiler infers from
        /// the argument, so specify it explicitly to register the object under an abstraction.
        /// </remarks>
        protected void Register<TSubsystem>(TSubsystem subsystem) where TSubsystem : class
        {
            var validSubsystem = subsystem ?? throw new ArgumentNullException(nameof(subsystem));

            // The creator is never invoked, because the registration already has its subsystem object.
            var registration = new Registration(() => validSubsystem) { Subsystem = validSubsystem };
            AddRegistration(typeof(TSubsystem), registration, validSubsystem);
        }

        /// <summary>
        /// Gets the subsystem object of the specified type, creating it first if it is requested for the first time.
        /// </summary>
        /// <typeparam name="TSubsystem">The subsystem type that the subsystem object was registered under.</typeparam>
        /// <returns>
        /// The subsystem object. Every request for <typeparamref name="TSubsystem"/> returns the same object.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// No subsystem is registered for <typeparamref name="TSubsystem"/>, the registered creator returned
        /// <see langword="null"/>, or the subsystem object was requested while it was being created, which means
        /// that its creator depends on it directly or through other subsystem objects.
        /// </exception>
        /// <exception cref="ObjectDisposedException">This facade has been disposed.</exception>
        /// <remarks>
        /// The subsystem type is matched exactly: a subsystem registered for an interface is not found when its
        /// concrete type is requested, and vice versa. Exceptions thrown by the creator are not caught and nothing is
        /// remembered about them: the next request invokes the creator again.
        /// </remarks>
        protected TSubsystem Get<TSubsystem>() where TSubsystem : class
        {
            ThrowIfDisposed();

            var subsystemType = typeof(TSubsystem);
            if (!_registrations.TryGetValue(subsystemType, out var registration))
            {
                throw new InvalidOperationException(
                    $"{GetType()} cannot provide subsystems of type {subsystemType} because none is registered " +
                    "for it.");
            }

            // A subsystem object that already exists is returned without taking the lock.
            return (TSubsystem)(registration.Subsystem ?? Create(registration, subsystemType));
        }

        /// <summary>
        /// Releases the resources used by this facade.
        /// </summary>
        /// <param name="disposing">
        /// <see langword="true"/> when called from <see cref="Dispose()"/>; <see langword="false"/> when called from
        /// the finalizer of a derived class, in which case other managed objects must not be touched.
        /// </param>
        /// <exception cref="AggregateException">
        /// One or more subsystem objects threw an exception while they were being disposed.
        /// </exception>
        /// <remarks>
        /// The first call marks the facade as disposed and disposes the subsystem objects that the facade created, in
        /// the reverse order in which they were created. Subsystem objects that were never requested do not exist, so
        /// there is nothing to dispose, and registered instances are left alone. A subsystem object that throws does
        /// not prevent the others from being disposed; the exceptions are thrown together after all of them have been
        /// disposed. Later calls do nothing. A derived class that holds resources of its own overrides this method,
        /// releases them first, and calls the base implementation last.
        /// </remarks>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            IDisposable[] ownedSubsystems;
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                ownedSubsystems = _ownedSubsystems.ToArray();
            }

            // The subsystem objects are disposed outside the lock, because their Dispose methods run arbitrary code.
            List<Exception>? failures = null;
            for (var index = ownedSubsystems.Length - 1; index >= 0; index--)
            {
                try
                {
                    ownedSubsystems[index].Dispose();
                }
                catch (Exception exception)
                {
                    failures ??= new List<Exception>();
                    failures.Add(exception);
                }
            }

            if (failures != null)
            {
                throw new AggregateException(
                    $"One or more subsystem objects of {GetType()} could not be disposed.", failures);
            }
        }

        /// <summary>
        /// Throws an <see cref="ObjectDisposedException"/> if this facade has been disposed. Operations of a derived
        /// class that do not request a subsystem object, which fails by itself once the facade is disposed, can call it
        /// to fail in the same way.
        /// </summary>
        /// <exception cref="ObjectDisposedException">This facade has been disposed.</exception>
        protected void ThrowIfDisposed()
        {
#if NET8_0_OR_GREATER
            ObjectDisposedException.ThrowIf(_disposed, this);
#else
            if (_disposed)
            {
                throw new ObjectDisposedException(GetType().FullName);
            }
#endif
        }

        private static bool ContainsReference(IEnumerable<object> objects, object value)
        {
            foreach (var item in objects)
            {
                if (ReferenceEquals(item, value))
                {
                    return true;
                }
            }

            return false;
        }

        private void AddRegistration(Type subsystemType, Registration registration, object? registeredInstance)
        {
            lock (_gate)
            {
                ThrowIfDisposed();

                if (!_registrations.TryAdd(subsystemType, registration))
                {
                    throw new InvalidOperationException(
                        $"{GetType()} already has a subsystem registered for type {subsystemType}.");
                }

                if (registeredInstance != null)
                {
                    _registeredInstances.Add(registeredInstance);

                    // A creator may have returned the object before it was registered, but instances are never owned.
                    _ownedSubsystems.RemoveAll(owned => ReferenceEquals(owned, registeredInstance));
                }
            }
        }

        private object Create(Registration registration, Type subsystemType)
        {
            lock (_gate)
            {
                ThrowIfDisposed();

                // Another thread may have created the subsystem object while this thread was waiting for the lock.
                var existing = registration.Subsystem;
                if (existing != null)
                {
                    return existing;
                }

                // The lock is held by the creating thread only, so a creation that is still in progress here is a
                // request made from within its own creator.
                if (registration.IsCreating)
                {
                    throw new InvalidOperationException(
                        $"A subsystem of type {subsystemType} was requested from {GetType()} while it was being " +
                        "created. Check whether its creator depends on it, directly or through other subsystems.");
                }

                object subsystem;
                registration.IsCreating = true;
                try
                {
                    subsystem = registration.Creator();
                }
                finally
                {
                    registration.IsCreating = false;
                }

                if (subsystem == null)
                {
                    throw new InvalidOperationException(
                        $"The creator registered in {GetType()} for subsystems of type {subsystemType} returned null.");
                }

                // An object is owned once, even when several creators return it, and never when it was registered as an
                // instance.
                if (subsystem is IDisposable disposable
                    && !ContainsReference(_ownedSubsystems, subsystem)
                    && !ContainsReference(_registeredInstances, subsystem))
                {
                    if (_disposed)
                    {
                        // The creator disposed the facade, so the facade can no longer own the new object.
                        disposable.Dispose();
                    }
                    else
                    {
                        _ownedSubsystems.Add(disposable);
                    }
                }

                ThrowIfDisposed();

                registration.Subsystem = subsystem;
                return subsystem;
            }
        }

        private sealed class Registration
        {
            private volatile object? _subsystem;

            public Registration(Func<object> creator)
            {
                Creator = creator;
            }

            public Func<object> Creator { get; }

            // Written under the lock and read without it, so the field is volatile to publish the object safely.
            public object? Subsystem
            {
                get { return _subsystem; }
                set { _subsystem = value; }
            }

            public bool IsCreating { get; set; }
        }
    }
}
