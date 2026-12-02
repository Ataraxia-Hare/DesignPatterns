using System;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// Defines a factory that supplies shared flyweight objects, one for each distinct key.
    /// </summary>
    /// <typeparam name="TKey">
    /// The type of the keys that identify the flyweights. A key stands for the intrinsic state of a flyweight, so
    /// requests with equal keys are answered with the same flyweight.
    /// </typeparam>
    /// <typeparam name="TFlyweight">
    /// The type of the flyweights. It is typically an interface whose operations receive the extrinsic state as
    /// arguments, so that clients cannot tell a shared flyweight from an object that is not shared.
    /// </typeparam>
    /// <remarks>
    /// The factory plays the role of the flyweight factory: it owns the pool of flyweights, so clients never create
    /// them directly and always share the existing instance of a key instead of making their own. Clients depend on
    /// this interface instead of a concrete factory, so the policy that decides how long flyweights are shared can be
    /// changed without touching them.
    /// <para>
    /// The interface is contravariant in <typeparamref name="TKey"/> and covariant in
    /// <typeparamref name="TFlyweight"/>. A factory that creates concrete flyweights can therefore be used as a factory
    /// of the flyweight interface they implement.
    /// </para>
    /// </remarks>
    public interface IFlyweightFactory<in TKey, out TFlyweight>
        where TKey : notnull
        where TFlyweight : class
    {
        /// <summary>
        /// Gets the flyweight that is shared for the specified key, creating it if there is none yet.
        /// </summary>
        /// <param name="key">The key that identifies the flyweight.</param>
        /// <returns>
        /// The flyweight for <paramref name="key"/>. Requests with equal keys return the same instance for as long as
        /// the factory shares it.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        TFlyweight GetFlyweight(TKey key);
    }
}
