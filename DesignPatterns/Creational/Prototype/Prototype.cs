namespace DesignPatterns.Creational
{
    /// <summary>
    /// A generic prototype implementation that creates new objects by copying an existing instance instead of
    /// constructing them from scratch.
    /// </summary>
    /// <remarks>
    /// <see cref="Clone"/> creates a shallow copy: the constructor of the type is not invoked and every field is copied
    /// as-is, so reference-type fields of the clone refer to the same objects as those of the original. The copy is
    /// then passed through <see cref="OnCloned"/>, which derived classes can override to deep copy such fields or to
    /// reset state that must not be shared.
    /// <para>
    /// <typeparamref name="T"/> must be the derived class itself, for example
    /// <c>class Document : Prototype&lt;Document&gt;</c>, or the root class of a hierarchy, for example
    /// <c>abstract class Shape : Prototype&lt;Shape&gt;</c>. In the latter case <see cref="Clone"/> returns an instance
    /// of the runtime type of the object being cloned.
    /// </para>
    /// <para>
    /// <see cref="Clone"/> only reads the state of the original and performs no synchronization. An instance can be
    /// cloned from several threads at the same time as long as it is not modified concurrently and
    /// <see cref="OnCloned"/> is thread-safe as well.
    /// </para>
    /// </remarks>
    /// <typeparam name="T">The type of the prototype and of the copies created from it.</typeparam>
    public abstract class Prototype<T> : IPrototype<T> where T : Prototype<T>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Prototype{T}"/> class.
        /// </summary>
        protected Prototype()
        {
        }

        /// <summary>
        /// Creates a copy of the current instance.
        /// </summary>
        /// <returns>
        /// A new instance of the same runtime type as the current instance, whose fields have been copied from it and
        /// which has been passed through <see cref="OnCloned"/>.
        /// </returns>
        public T Clone()
        {
            var clone = (T)MemberwiseClone();
            clone.OnCloned((T)this);
            return clone;
        }

        /// <summary>
        /// Called on every clone right after its fields have been copied from <paramref name="source"/> and before it
        /// is returned from <see cref="Clone"/>. This method can be overridden in derived classes to provide custom
        /// copy logic, such as deep copying reference-type fields or resetting state that must not be shared.
        /// </summary>
        /// <param name="source">The instance that was cloned. It should be treated as read-only.</param>
        /// <remarks>
        /// When this method runs, the fields of the clone still hold the same values as the fields of
        /// <paramref name="source"/>, so reference-type fields refer to the same objects. If this method throws, the
        /// exception propagates out of <see cref="Clone"/> and the partially initialized clone is discarded.
        /// </remarks>
        protected virtual void OnCloned(T source)
        {
        }
    }
}
