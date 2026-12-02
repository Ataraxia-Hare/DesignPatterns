using System;

namespace DesignPatterns.Behavioral
{
    /// <summary>
    /// A base handler for the Chain of Responsibility pattern that forwards a request until one handler accepts it.
    /// </summary>
    /// <remarks>
    /// Derived classes implement <see cref="TryHandleCore"/> to handle one request or decline it. The first handler
    /// that returns <see langword="true"/> supplies the result; later handlers are not called. If every handler
    /// declines, <see cref="TryHandle"/> returns <see langword="false"/> with the default result.
    /// <para>
    /// The successor is fixed at construction, so chains are built from the tail towards the head and cannot acquire
    /// cycles through this API. Multiple heads can share a tail. Traversal is iterative and does not consume one stack
    /// frame per handler. Each call starts at the handler on which it is invoked.
    /// </para>
    /// <para>
    /// Requests are delivered synchronously, without copying reference-type requests. Exceptions propagate unchanged
    /// and stop traversal; partial effects of a handler are not rolled back. Declining handlers should not perform
    /// work that requires the request to have been accepted.
    /// </para>
    /// <para>
    /// This class never owns or disposes requests, results or successors. Its links are immutable, but thread safety,
    /// repeatability and reentrancy depend on the concrete handlers and requests. No synchronization is added.
    /// </para>
    /// </remarks>
    /// <typeparam name="TRequest">The non-null request type understood by every handler in the chain.</typeparam>
    /// <typeparam name="TResult">The result type supplied by the handler that accepts a request.</typeparam>
    public abstract class Handler<TRequest, TResult> where TRequest : notnull
    {
        private readonly Handler<TRequest, TResult>? _next;

        /// <summary>
        /// Initializes a new handler with an optional successor, without processing a request.
        /// </summary>
        /// <param name="next">
        /// The next handler to try when this handler declines, or <see langword="null"/> to end the chain.
        /// </param>
        protected Handler(Handler<TRequest, TResult>? next = null)
        {
            _next = next;
        }

        /// <summary>
        /// Offers a request to this handler and its successors in order, stopping at the first one that accepts it.
        /// </summary>
        /// <param name="request">The request to process.</param>
        /// <param name="result">
        /// The accepting handler's result when this method returns <see langword="true"/>; otherwise,
        /// <see langword="default"/>. A successful result can itself be the default value, including
        /// <see langword="null"/> when <typeparamref name="TResult"/> permits it.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if a handler accepted the request; <see langword="false"/> if every handler declined.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="request"/> is <see langword="null"/>.</exception>
        public bool TryHandle(TRequest request, out TResult result)
        {
            var validRequest = request ?? throw new ArgumentNullException(nameof(request));

            for (Handler<TRequest, TResult>? handler = this; handler != null; handler = handler._next)
            {
                if (handler.TryHandleCore(validRequest, out result))
                {
                    return true;
                }
            }

            result = default!;
            return false;
        }

        /// <summary>
        /// Attempts to handle a request locally, without invoking any successor.
        /// </summary>
        /// <param name="request">The non-null request supplied to <see cref="TryHandle"/>.</param>
        /// <param name="result">
        /// The result when this handler accepts the request; otherwise, an ignored value.
        /// </param>
        /// <returns>
        /// <see langword="true"/> to accept the request and stop traversal; <see langword="false"/> to try the successor.
        /// </returns>
        protected abstract bool TryHandleCore(TRequest request, out TResult result);
    }
}
