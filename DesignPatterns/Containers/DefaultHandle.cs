using System.Diagnostics.CodeAnalysis;

namespace DesignPatterns.Containers
{
    /// <summary>
    /// Provides a replaceable handle with a persistent default instance.
    /// </summary>
    /// <typeparam name="THandle">The reference type of the handle.</typeparam>
    /// <typeparam name="TDefault">The default implementation with a public parameterless constructor.</typeparam>
    /// <remarks>Instances are not thread-safe.</remarks>
    public abstract class DefaultHandle<THandle, TDefault>
        where THandle : class
        where TDefault : class, THandle, new()
    {
        private THandle _handle;

        /// <summary>
        /// Creates the default instance and sets it as the current handle.
        /// </summary>
        protected DefaultHandle()
        {
            Default = new TDefault();
            _handle = Default;
        }

        /// <summary>
        /// Gets the original instance created during construction.
        /// </summary>
        public TDefault Default { get; }

        /// <summary>
        /// Gets or replaces the current handle. Assigning <see langword="null"/> restores <see cref="Default"/>.
        /// </summary>
        [AllowNull]
        public THandle Handle
        {
            get => _handle;
            set => _handle = value ?? Default;
        }

        /// <summary>
        /// Gets a value indicating whether the current handle references the original default instance.
        /// </summary>
        public bool IsDefault => ReferenceEquals(_handle, Default);

        /// <summary>
        /// Restores the original default instance as the current handle.
        /// </summary>
        public void Reset() => _handle = Default;
    }
}
