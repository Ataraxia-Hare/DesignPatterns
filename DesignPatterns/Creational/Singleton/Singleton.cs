namespace DesignPatterns.Creational
{
    /// <summary>
    /// A generic singleton implementation that ensures only one instance of a class is created and provides a global
    /// point of access to that instance.
    /// </summary>
    /// <typeparam name="T">The type of the singleton instance.</typeparam>
    public abstract class Singleton<T> where T : Singleton<T>, new()
    {
        private static T? _instance;

        /// <summary>
        /// Gets the singleton instance of the specified type <typeparamref name="T"/>, creating it on first access.
        /// </summary>
        public static T Instance
        {
            get
            {
                if (_instance == null)
                {
                    var created = new T();
                    created.OnCreate();
                    _instance = created;
                }

                return _instance;
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Singleton{T}"/> class.
        /// </summary>
        protected Singleton()
        {
        }

        /// <summary>
        /// Called once for the singleton instance, right after it is constructed and before it is first returned from
        /// <see cref="Instance"/>. This method can be overridden in derived classes to provide custom initialization
        /// logic.
        /// </summary>
        /// <remarks>
        /// If this method throws, the partially initialized instance is discarded and creation is attempted again on the
        /// next access of <see cref="Instance"/>.
        /// </remarks>
        protected virtual void OnCreate()
        {
        }
    }
}
