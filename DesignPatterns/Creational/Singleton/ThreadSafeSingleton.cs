using System;
using System.Threading;

namespace DesignPatterns.Creational
{
    /// <summary>
    /// A generic, thread-safe singleton implementation that ensures only one instance of a class is created, even when
    /// the instance is first accessed from multiple threads concurrently, and provides a global point of access to that
    /// instance.
    /// </summary>
    /// <remarks>
    /// The instance is created lazily on first access of <see cref="Instance"/>. Creation, including the call to
    /// <see cref="OnCreate"/>, is performed exactly once; other threads that access <see cref="Instance"/> during
    /// creation are blocked until the fully initialized instance is available.
    /// <para>
    /// If the constructor of <typeparamref name="T"/> or <see cref="OnCreate"/> throws an exception, the exception is
    /// cached and rethrown on every subsequent access of <see cref="Instance"/>.
    /// </para>
    /// </remarks>
    /// <typeparam name="T">The type of the singleton instance.</typeparam>
    public abstract class ThreadSafeSingleton<T> where T : ThreadSafeSingleton<T>, new()
    {
        private static readonly Lazy<T> InstanceLazy =
            new Lazy<T>(CreateInstance, LazyThreadSafetyMode.ExecutionAndPublication);

        /// <summary>
        /// Initializes a new instance of the <see cref="ThreadSafeSingleton{T}"/> class.
        /// </summary>
        protected ThreadSafeSingleton()
        {
        }

        /// <summary>
        /// Gets the singleton instance of the specified type <typeparamref name="T"/>, creating it on first access.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// <see cref="Instance"/> is accessed recursively while the instance is being created.
        /// </exception>
        public static T Instance
        {
            get { return InstanceLazy.Value; }
        }

        /// <summary>
        /// Gets a value indicating whether the singleton instance of type <typeparamref name="T"/> has been created.
        /// </summary>
        public static bool IsInstanceCreated
        {
            get { return InstanceLazy.IsValueCreated; }
        }

        /// <summary>
        /// Called exactly once after the singleton instance is constructed and before it is published through
        /// <see cref="Instance"/>. This method can be overridden in derived classes to provide custom initialization
        /// logic.
        /// </summary>
        /// <remarks>
        /// Do not access <see cref="Instance"/> from this method; doing so throws an
        /// <see cref="InvalidOperationException"/>.
        /// </remarks>
        protected virtual void OnCreate()
        {
        }

        private static T CreateInstance()
        {
            var instance = new T();
            instance.OnCreate();
            return instance;
        }
    }
}
