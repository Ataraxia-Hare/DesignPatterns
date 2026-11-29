namespace DesignPatterns.Creational
{
    /// <summary>
    /// Defines an object that can create copies of itself, so that new objects can be produced by cloning an existing
    /// instance (the prototype) instead of constructing them from scratch.
    /// </summary>
    /// <remarks>
    /// Unlike <see cref="System.ICloneable"/>, the copy is strongly typed. Whether <see cref="Clone"/> performs a
    /// shallow or a deep copy is up to the implementation, which should document it.
    /// </remarks>
    /// <typeparam name="T">The type of the copies created by <see cref="Clone"/>.</typeparam>
    public interface IPrototype<out T>
    {
        /// <summary>
        /// Creates a new object that is a copy of the current instance.
        /// </summary>
        /// <returns>A new object that is a copy of this instance.</returns>
        T Clone();
    }
}
