using System;
using System.Threading;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A generic, thread-safe abstraction for the Bridge pattern whose implementor can be exchanged at run time. Like
    /// <see cref="Bridge{TImplementor}"/> it decouples an abstraction from its implementation, but the reference to the
    /// implementor is not fixed: derived classes replace it by calling <see cref="SwitchImplementor"/>, for example to
    /// redirect the output of a component to another target without recreating it or losing its state.
    /// </summary>
    /// <remarks>
    /// Derived classes implement their operations by delegating to <see cref="Implementor"/> and decide whether and how
    /// clients can trigger a switch, typically by exposing <see cref="SwitchImplementor"/> under a domain-specific
    /// name, so that clients never see the implementor type.
    /// <para>
    /// Reading <see cref="Implementor"/> is lock-free and a switch is published atomically, so every read observes
    /// either the previous or the new implementor. An operation that needs the implementor more than once should read
    /// <see cref="Implementor"/> once into a local variable and use that variable for the whole operation; otherwise a
    /// switch that happens in between makes it use two different implementors. An operation that is already running
    /// when a switch is published keeps using the implementor it obtained.
    /// </para>
    /// <para>
    /// Switches are serialized by an internal lock, so <see cref="OnSwitching"/> is never run concurrently and the
    /// transitions of concurrent switches form a chain in which the new implementor of one switch is the previous
    /// implementor of the next. The bridge never takes ownership of an implementor and never disposes it: because
    /// running operations may still use the previous implementor after a switch, releasing it is the responsibility of
    /// the caller, who knows when it is no longer in use.
    /// </para>
    /// <para>
    /// Whether the operations of a derived class are thread-safe depends on the derived class and the implementors.
    /// </para>
    /// </remarks>
    /// <typeparam name="TImplementor">
    /// The type of the implementor. It is typically an interface or an abstract class that declares the primitive
    /// operations the abstraction is built on, so that the abstraction does not depend on concrete implementors.
    /// </typeparam>
    public abstract class SwitchableBridge<TImplementor> where TImplementor : class
    {
        private readonly object _switchLock = new object();
        private TImplementor _implementor;
        private bool _isSwitching;

        /// <summary>
        /// Initializes a new instance of the <see cref="SwitchableBridge{TImplementor}"/> class that initially
        /// delegates to the specified implementor.
        /// </summary>
        /// <param name="implementor">
        /// The implementor that performs the primitive operations of this abstraction until it is switched. It is not
        /// passed to <see cref="OnSwitching"/>.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="implementor"/> is <see langword="null"/>.</exception>
        protected SwitchableBridge(TImplementor implementor)
        {
            _implementor = implementor ?? throw new ArgumentNullException(nameof(implementor));
        }

        /// <summary>
        /// Gets the implementor that this abstraction currently delegates its primitive operations to. It is never
        /// <see langword="null"/> and changes only when <see cref="SwitchImplementor"/> publishes a new implementor.
        /// </summary>
        protected TImplementor Implementor
        {
            get { return Volatile.Read(ref _implementor); }
        }

        /// <summary>
        /// Replaces the current implementor with the specified one. <see cref="OnSwitching"/> is called first; the new
        /// implementor is published, so that subsequent reads of <see cref="Implementor"/> return it, only if that
        /// call returns normally. Nothing happens when the specified implementor is the current one.
        /// </summary>
        /// <param name="implementor">The implementor to use from now on.</param>
        /// <exception cref="ArgumentNullException"><paramref name="implementor"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// This method is called while an implementor is being switched, which happens when it is called from
        /// <see cref="OnSwitching"/>.
        /// </exception>
        /// <remarks>
        /// If <see cref="OnSwitching"/> throws, the exception is propagated to the caller, the current implementor is
        /// left unchanged and later switches work normally.
        /// </remarks>
        protected void SwitchImplementor(TImplementor implementor)
        {
            var newImplementor = implementor ?? throw new ArgumentNullException(nameof(implementor));

            lock (_switchLock)
            {
                if (_isSwitching)
                {
                    throw new InvalidOperationException(
                        $"{nameof(SwitchImplementor)} cannot be called while the implementor is being switched, " +
                        $"for example from {nameof(OnSwitching)}.");
                }

                var oldImplementor = _implementor;
                if (ReferenceEquals(oldImplementor, newImplementor))
                {
                    return;
                }

                _isSwitching = true;
                try
                {
                    OnSwitching(oldImplementor, newImplementor);
                    Volatile.Write(ref _implementor, newImplementor);
                }
                finally
                {
                    _isSwitching = false;
                }
            }
        }

        /// <summary>
        /// Called for every switch to a different implementor, after the new implementor has been validated and before
        /// it is published, so <see cref="Implementor"/> still returns <paramref name="oldImplementor"/> while this
        /// method runs. This method can be overridden in derived classes to validate or prepare the new implementor, or
        /// to reject the switch by throwing.
        /// </summary>
        /// <param name="oldImplementor">The implementor that is currently in use.</param>
        /// <param name="newImplementor">
        /// The implementor that is about to replace <paramref name="oldImplementor"/>.
        /// </param>
        /// <remarks>
        /// This method is not called for the implementor passed to the constructor, nor when
        /// <see cref="SwitchImplementor"/> is called with the current implementor. If it throws, the exception is
        /// propagated to the caller of <see cref="SwitchImplementor"/> and the switch is abandoned.
        /// <para>
        /// This method runs while the internal lock is held. It must not wait for another thread that switches the
        /// implementor, and calling <see cref="SwitchImplementor"/> from it throws an
        /// <see cref="InvalidOperationException"/>.
        /// </para>
        /// </remarks>
        protected virtual void OnSwitching(TImplementor oldImplementor, TImplementor newImplementor)
        {
        }
    }
}
