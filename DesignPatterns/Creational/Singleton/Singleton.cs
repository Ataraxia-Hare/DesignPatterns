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
        /// Gets the singleton instance of the specified type <typeparamref name="T"/>.
        /// </summary>
        public static T Instance
        {
            get
            {
                _instance ??= new T();
                _instance.OnCreate();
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
        /// Called when the singleton instance is created. This method can be overridden in derived classes to provide custom
        /// initialization logic.
        /// </summary>
        protected virtual void OnCreate()
        {
        }
    }
}
