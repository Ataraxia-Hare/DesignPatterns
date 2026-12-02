using System;
using System.Threading;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A generic base class for a virtual proxy, a <see cref="Proxy{TSubject}"/> that defers creating an expensive
    /// subject until an operation actually needs it. The subject is created at most once, even when the first
    /// operations are invoked from multiple threads at the same time.
    /// </summary>
    /// <remarks>
    /// A derived class implements <see cref="CreateSubject"/> to create the real subject, and forwards the members of
    /// <typeparamref name="TSubject"/> through <see cref="Proxy{TSubject}.Invoke{TResult}"/> or
    /// <see cref="Proxy{TSubject}.Invoke(Action{TSubject}, string)"/> as described for <see cref="Proxy{TSubject}"/>.
    /// Members that can be answered without the subject, such as metadata known in advance, can be implemented
    /// directly so that they never cause the subject to be created.
    /// <para>
    /// The subject is created by the first invocation that reaches it, after
    /// <see cref="Proxy{TSubject}.OnInvoking(string)"/> has allowed the operation, so a denied operation never creates
    /// the subject. Creation uses double-checked locking: once the subject is created, operations use it without
    /// locking, and threads that arrive while it is being created wait for it and then use the same instance.
    /// </para>
    /// <para>
    /// If <see cref="CreateSubject"/> throws or returns <see langword="null"/>, the invocation fails like an operation
    /// of the subject would: <see cref="Proxy{TSubject}.OnInvocationFailed(string, Exception)"/> is called and the
    /// exception is propagated to the caller. Unlike <see cref="Creational.ThreadSafeSingleton{T}"/>, the failure is not
    /// cached, so the next invocation tries to create the subject again, which allows recovering from transient
    /// failures such as an unavailable file or network connection.
    /// </para>
    /// <para>
    /// This class never disposes the subject that it created. A derived class that creates a disposable subject is
    /// responsible for disposing it.
    /// </para>
    /// </remarks>
    /// <typeparam name="TSubject">
    /// The type of the subject. It is typically an interface that both the real subject and the derived proxy
    /// implement, so that clients cannot tell them apart.
    /// </typeparam>
    public abstract class VirtualProxy<TSubject> : Proxy<TSubject> where TSubject : class
    {
        private readonly object _creationLock = new object();
        private bool _isCreatingSubject;
        private TSubject? _subject;

        /// <summary>
        /// Initializes a new instance of the <see cref="VirtualProxy{TSubject}"/> class. The subject is not created
        /// until an operation needs it.
        /// </summary>
        protected VirtualProxy()
        {
        }

        /// <summary>
        /// Gets a value indicating whether the subject has been created.
        /// </summary>
        public bool IsSubjectCreated
        {
            get { return Volatile.Read(ref _subject) != null; }
        }

        /// <summary>
        /// Creates the real subject. This factory method is called by the first invocation that reaches the subject, and
        /// again by the next invocation if it failed.
        /// </summary>
        /// <returns>The real subject that the operations are forwarded to. It must not be <see langword="null"/>.</returns>
        /// <remarks>
        /// Calls are serialized, so this method is never called by two threads at the same time. Do not invoke
        /// operations of this proxy from this method; doing so throws an <see cref="InvalidOperationException"/>.
        /// </remarks>
        protected abstract TSubject CreateSubject();

        private protected sealed override TSubject GetSubject()
        {
            var subject = Volatile.Read(ref _subject);
            if (subject != null)
            {
                return subject;
            }

            lock (_creationLock)
            {
                subject = _subject;
                if (subject != null)
                {
                    return subject;
                }

                // The lock is reentrant, so only a call from CreateSubject on the same thread can get here.
                if (_isCreatingSubject)
                {
                    throw new InvalidOperationException(
                        $"The factory method {GetType().FullName}.{nameof(CreateSubject)} invoked an operation of " +
                        "the proxy whose subject it is creating.");
                }

                _isCreatingSubject = true;
                try
                {
                    subject = CreateSubject() ?? throw new InvalidOperationException(
                        $"The factory method {GetType().FullName}.{nameof(CreateSubject)} returned null.");
                }
                finally
                {
                    _isCreatingSubject = false;
                }

                Volatile.Write(ref _subject, subject);
                return subject;
            }
        }
    }
}
