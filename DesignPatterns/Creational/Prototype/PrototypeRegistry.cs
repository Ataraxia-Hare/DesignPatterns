using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace DesignPatterns.Creational
{
    /// <summary>
    /// A thread-safe registry of prototypes that creates new objects by cloning the prototype registered under a key.
    /// </summary>
    /// <remarks>
    /// The registry plays the role of the prototype manager: clients ask for an object by key and receive a fresh copy
    /// of the registered prototype, without knowing its concrete type or how it was configured. Registering a
    /// differently configured instance under a new key is enough to introduce a new variation, without writing a new
    /// class.
    /// <para>
    /// The registry stores the instance that is passed to <see cref="Register"/> and never exposes it: clients only
    /// ever receive clones. The instance is not copied on registration, so it must not be modified afterwards;
    /// otherwise, every clone created from it reflects the change.
    /// </para>
    /// <para>
    /// All members are thread-safe. Registering or removing a prototype is atomic, so a concurrent
    /// <see cref="Create"/> clones either the previous or the new prototype. Cloning itself is performed outside of any
    /// lock, which requires <see cref="IPrototype{T}.Clone"/> of the registered prototypes to support concurrent calls;
    /// this holds for <see cref="Prototype{T}"/> as long as the prototype is not modified.
    /// </para>
    /// </remarks>
    /// <typeparam name="TKey">The type of the keys that identify the registered prototypes.</typeparam>
    /// <typeparam name="TPrototype">
    /// The type of the registered prototypes and of the clones created from them. This is usually the root type of a
    /// class hierarchy derived from <see cref="Prototype{T}"/>, so that prototypes of different concrete types can be
    /// registered side by side.
    /// </typeparam>
    public sealed class PrototypeRegistry<TKey, TPrototype>
        where TKey : notnull
        where TPrototype : class, IPrototype<TPrototype>
    {
        private readonly ConcurrentDictionary<TKey, TPrototype> _prototypes =
            new ConcurrentDictionary<TKey, TPrototype>();

        /// <summary>
        /// Gets the number of registered prototypes.
        /// </summary>
        public int Count
        {
            get { return _prototypes.Count; }
        }

        /// <summary>
        /// Registers a prototype under the specified key, replacing the prototype that is already registered under that
        /// key, if any.
        /// </summary>
        /// <param name="key">The key to register the prototype under.</param>
        /// <param name="prototype">
        /// The prototype to clone whenever a new object is requested for <paramref name="key"/>. It must not be modified
        /// after it has been registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="key"/> or <paramref name="prototype"/> is <see langword="null"/>.
        /// </exception>
        public void Register(TKey key, TPrototype prototype)
        {
            var validKey = key ?? throw new ArgumentNullException(nameof(key));
            var validPrototype = prototype ?? throw new ArgumentNullException(nameof(prototype));

            _prototypes[validKey] = validPrototype;
        }

        /// <summary>
        /// Removes the prototype that is registered under the specified key.
        /// </summary>
        /// <param name="key">The key of the prototype to remove.</param>
        /// <returns>
        /// <see langword="true"/> if a prototype was registered under <paramref name="key"/> and has been removed;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        public bool Unregister(TKey key)
        {
            var validKey = key ?? throw new ArgumentNullException(nameof(key));

            return _prototypes.TryRemove(validKey, out _);
        }

        /// <summary>
        /// Determines whether a prototype is registered under the specified key.
        /// </summary>
        /// <param name="key">The key to look for.</param>
        /// <returns>
        /// <see langword="true"/> if a prototype is registered under <paramref name="key"/>; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// The result can be outdated as soon as it is returned if other threads register or remove prototypes. Use
        /// <see cref="TryCreate"/> to look up and clone a prototype in a single atomic step.
        /// </remarks>
        public bool IsRegistered(TKey key)
        {
            var validKey = key ?? throw new ArgumentNullException(nameof(key));

            return _prototypes.ContainsKey(validKey);
        }

        /// <summary>
        /// Creates a new object by cloning the prototype that is registered under the specified key.
        /// </summary>
        /// <param name="key">The key of the prototype to clone.</param>
        /// <returns>A clone of the prototype registered under <paramref name="key"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <exception cref="KeyNotFoundException">No prototype is registered under <paramref name="key"/>.</exception>
        /// <remarks>
        /// The registered prototype itself is never returned, so changes made to the clone do not affect it or any other
        /// clone. Exceptions thrown while cloning are not caught.
        /// </remarks>
        public TPrototype Create(TKey key)
        {
            var validKey = key ?? throw new ArgumentNullException(nameof(key));

            if (!_prototypes.TryGetValue(validKey, out var prototype))
            {
                throw new KeyNotFoundException($"No prototype is registered for the key '{validKey}'.");
            }

            return prototype.Clone();
        }

        /// <summary>
        /// Creates a new object by cloning the prototype that is registered under the specified key, if there is one.
        /// </summary>
        /// <param name="key">The key of the prototype to clone.</param>
        /// <param name="clone">
        /// When this method returns <see langword="true"/>, contains a clone of the prototype registered under
        /// <paramref name="key"/>; otherwise, <see langword="null"/>.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if a prototype is registered under <paramref name="key"/>; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Unlike <see cref="IsRegistered"/> followed by <see cref="Create"/>, this method cannot fail because another
        /// thread removed the prototype in between. Exceptions thrown while cloning are not caught.
        /// </remarks>
        public bool TryCreate(TKey key, [NotNullWhen(true)] out TPrototype? clone)
        {
            var validKey = key ?? throw new ArgumentNullException(nameof(key));

            if (_prototypes.TryGetValue(validKey, out var prototype))
            {
                clone = prototype.Clone();
                return true;
            }

            clone = null;
            return false;
        }
    }
}
