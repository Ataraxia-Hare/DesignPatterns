using System;
using System.Runtime.CompilerServices;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A generic base class for the Proxy pattern. A proxy implements the same interface as a real subject and stands
    /// in for it, so that clients use the proxy exactly as they would use the subject, while the proxy controls every
    /// access to it.
    /// </summary>
    /// <remarks>
    /// A derived class implements the subject interface <typeparamref name="TSubject"/> and forwards every member that
    /// it controls through <see cref="Invoke{TResult}"/> or <see cref="Invoke(Action{TSubject}, string)"/>, for example
    /// <c>public string Load(string name) =&gt; Invoke(subject =&gt; subject.Load(name));</c>. Each invocation is a
    /// template method: it calls <see cref="OnInvoking"/> before the subject is reached, then the operation, and then
    /// <see cref="OnInvoked"/> if the operation succeeded or <see cref="OnInvocationFailed"/> if it threw. Overriding
    /// these hooks yields the common kinds of proxy:
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// A protection proxy throws from <see cref="OnInvoking"/> to deny an operation, so the subject is never reached.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// A logging or smart reference proxy records, counts or measures the operations in the hooks.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// A caching proxy answers a member from its cache and only invokes the subject on a cache miss.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// A virtual proxy defers creating an expensive subject until an operation needs it; derive from
    /// <see cref="VirtualProxy{TSubject}"/> for that.
    /// </description>
    /// </item>
    /// </list>
    /// <para>
    /// The hooks identify an operation by name. By default, this is the name of the member that called
    /// <see cref="Invoke{TResult}"/>, such as the method or property of <typeparamref name="TSubject"/> that the
    /// derived class implements, so <c>nameof(Load)</c> can be used to recognize it. A different name can be passed
    /// explicitly, for example to distinguish overloads.
    /// </para>
    /// <para>
    /// The proxy never takes ownership of the subject and never disposes it. This class holds no mutable state, so
    /// operations can be invoked from multiple threads at the same time as long as the subject and the overridden hooks
    /// are thread-safe. For an operation that returns a task, the hooks run when the task is returned, not when it
    /// completes.
    /// </para>
    /// </remarks>
    /// <typeparam name="TSubject">
    /// The type of the subject. It is typically an interface that both the real subject and the derived proxy
    /// implement, so that clients cannot tell them apart.
    /// </typeparam>
    public abstract class Proxy<TSubject> where TSubject : class
    {
        private readonly TSubject? _subject;

        /// <summary>
        /// Initializes a new instance of the <see cref="Proxy{TSubject}"/> class that controls access to the specified
        /// subject.
        /// </summary>
        /// <param name="subject">The real subject that the operations are forwarded to.</param>
        /// <exception cref="ArgumentNullException"><paramref name="subject"/> is <see langword="null"/>.</exception>
        protected Proxy(TSubject subject)
        {
            _subject = subject ?? throw new ArgumentNullException(nameof(subject));
        }

        // Only VirtualProxy<TSubject> uses this constructor; it supplies the subject by overriding GetSubject.
        private protected Proxy()
        {
        }

        /// <summary>
        /// Invokes an operation that returns a value on the subject, running the hooks before and after it.
        /// </summary>
        /// <typeparam name="TResult">The type of the value returned by the operation.</typeparam>
        /// <param name="operation">The operation to invoke. It receives the subject as its argument.</param>
        /// <param name="operationName">
        /// The name that identifies the operation in the hooks. It defaults to the name of the calling member.
        /// </param>
        /// <returns>The value returned by <paramref name="operation"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="operation"/> or <paramref name="operationName"/> is <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// <see cref="OnInvoking"/> runs first; if it throws, the exception is propagated and neither the operation nor
        /// any other hook runs. If the operation throws, <see cref="OnInvocationFailed"/> is called and the original
        /// exception is rethrown. Otherwise, <see cref="OnInvoked"/> is called before the value is returned; an
        /// exception thrown by <see cref="OnInvoked"/> is propagated without calling
        /// <see cref="OnInvocationFailed"/>.
        /// </remarks>
        protected TResult Invoke<TResult>(
            Func<TSubject, TResult> operation,
            [CallerMemberName] string operationName = "")
        {
            var validOperation = operation ?? throw new ArgumentNullException(nameof(operation));
            var validOperationName = operationName ?? throw new ArgumentNullException(nameof(operationName));

            OnInvoking(validOperationName);

            TResult result;
            try
            {
                result = validOperation(GetSubject());
            }
            catch (Exception exception)
            {
                OnInvocationFailed(validOperationName, exception);
                throw;
            }

            OnInvoked(validOperationName);
            return result;
        }

        /// <summary>
        /// Invokes an operation that does not return a value on the subject, running the hooks before and after it.
        /// </summary>
        /// <param name="operation">The operation to invoke. It receives the subject as its argument.</param>
        /// <param name="operationName">
        /// The name that identifies the operation in the hooks. It defaults to the name of the calling member.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="operation"/> or <paramref name="operationName"/> is <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// The hooks run exactly as described for <see cref="Invoke{TResult}"/>.
        /// </remarks>
        protected void Invoke(Action<TSubject> operation, [CallerMemberName] string operationName = "")
        {
            var validOperation = operation ?? throw new ArgumentNullException(nameof(operation));

            Invoke<object?>(
                subject =>
                {
                    validOperation(subject);
                    return null;
                },
                operationName);
        }

        /// <summary>
        /// Called before an operation is forwarded to the subject. This method can be overridden in derived classes to
        /// check whether the operation is allowed, or to record that it starts.
        /// </summary>
        /// <param name="operationName">The name that identifies the operation.</param>
        /// <remarks>
        /// Throw an exception, typically an <see cref="UnauthorizedAccessException"/> or an
        /// <see cref="InvalidOperationException"/>, to deny the operation. The exception is propagated to the caller,
        /// the subject is not reached, and neither <see cref="OnInvoked"/> nor <see cref="OnInvocationFailed"/> is
        /// called.
        /// </remarks>
        protected virtual void OnInvoking(string operationName)
        {
        }

        /// <summary>
        /// Called after an operation has been forwarded to the subject and has completed successfully. This method can
        /// be overridden in derived classes to record the outcome of the operation.
        /// </summary>
        /// <param name="operationName">The name that identifies the operation.</param>
        /// <remarks>
        /// If this method throws, the exception is propagated to the caller and the result of the operation is
        /// discarded. The operation has already taken effect on the subject at that point.
        /// </remarks>
        protected virtual void OnInvoked(string operationName)
        {
        }

        /// <summary>
        /// Called when an operation that was forwarded to the subject throws an exception. This method can be
        /// overridden in derived classes to record the failure.
        /// </summary>
        /// <param name="operationName">The name that identifies the operation.</param>
        /// <param name="exception">The exception thrown by the operation. It is rethrown after this method returns.</param>
        /// <remarks>
        /// The failure cannot be suppressed: after this method returns, the original exception is rethrown with its
        /// stack trace preserved. If this method throws, its exception replaces the original one.
        /// </remarks>
        protected virtual void OnInvocationFailed(string operationName, Exception exception)
        {
        }

        private protected virtual TSubject GetSubject()
        {
            return _subject!;
        }
    }
}
