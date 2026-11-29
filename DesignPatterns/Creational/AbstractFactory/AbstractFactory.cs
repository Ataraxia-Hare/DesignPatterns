using System;
using System.Collections.Generic;

namespace DesignPatterns.Creational
{
    /// <summary>
    /// A generic abstract factory that creates a family of related products without exposing their concrete types to
    /// its clients.
    /// </summary>
    /// <remarks>
    /// Every derived class is a concrete factory for one product family. It registers a creator for each product it can
    /// build, typically in its constructor, using an abstract product type (an interface or a base class) as the key.
    /// Clients depend only on <see cref="AbstractFactory"/> and on the abstract product types, so replacing the factory
    /// replaces the whole family at once and keeps the products consistent with each other.
    /// <para>
    /// Registration is not synchronized. Register all products before the factory is shared between threads; after
    /// that, <see cref="Create{TProduct}"/> and <see cref="CanCreate{TProduct}"/> only read state and can be called
    /// concurrently.
    /// </para>
    /// </remarks>
    public abstract class AbstractFactory
    {
        private readonly Dictionary<Type, Func<object>> _creators = new Dictionary<Type, Func<object>>();

        /// <summary>
        /// Initializes a new instance of the <see cref="AbstractFactory"/> class.
        /// </summary>
        protected AbstractFactory()
        {
        }

        /// <summary>
        /// Creates a product of the specified abstract type by invoking the creator registered for it.
        /// </summary>
        /// <typeparam name="TProduct">The abstract product type that the creator was registered for.</typeparam>
        /// <returns>The product returned by the registered creator.</returns>
        /// <exception cref="InvalidOperationException">
        /// No creator is registered for <typeparamref name="TProduct"/>, or the registered creator returned
        /// <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// The product type is matched exactly: a creator registered for an interface is not found when its concrete
        /// type is requested, and vice versa. Exceptions thrown by the creator are not caught.
        /// </remarks>
        public TProduct Create<TProduct>() where TProduct : class
        {
            if (!_creators.TryGetValue(typeof(TProduct), out var creator))
            {
                throw new InvalidOperationException(
                    $"{GetType()} cannot create products of type {typeof(TProduct)} because no creator is registered for it.");
            }

            var product = creator();
            if (product == null)
            {
                throw new InvalidOperationException(
                    $"The creator registered in {GetType()} for products of type {typeof(TProduct)} returned null.");
            }

            return (TProduct)product;
        }

        /// <summary>
        /// Determines whether this factory can create products of the specified abstract type.
        /// </summary>
        /// <typeparam name="TProduct">The abstract product type to look for.</typeparam>
        /// <returns>
        /// <see langword="true"/> if a creator is registered for <typeparamref name="TProduct"/>; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        public bool CanCreate<TProduct>() where TProduct : class
        {
            return _creators.ContainsKey(typeof(TProduct));
        }

        /// <summary>
        /// Registers the creator that builds products of the specified abstract type for this factory's family.
        /// </summary>
        /// <typeparam name="TProduct">
        /// The abstract product type that clients request through <see cref="Create{TProduct}"/>.
        /// </typeparam>
        /// <param name="creator">
        /// A delegate that is invoked on every call to <see cref="Create{TProduct}"/>. It normally returns a new
        /// product, but it may return a shared one when the product is meant to be shared. It may call
        /// <see cref="Create{TProduct}"/> to obtain other products of the same family that the product depends on.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="creator"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// A creator is already registered for <typeparamref name="TProduct"/>.
        /// </exception>
        /// <remarks>
        /// Call this method from the constructor of the derived class and specify <typeparamref name="TProduct"/>
        /// explicitly, for example <c>Register&lt;IButton&gt;(() =&gt; new LightButton())</c>. If the type argument is
        /// inferred from the delegate instead, the creator is registered under the concrete type and requests for the
        /// abstract type fail.
        /// </remarks>
        protected void Register<TProduct>(Func<TProduct> creator) where TProduct : class
        {
            var validCreator = creator ?? throw new ArgumentNullException(nameof(creator));

            var productType = typeof(TProduct);
            if (_creators.ContainsKey(productType))
            {
                throw new InvalidOperationException(
                    $"{GetType()} already has a creator registered for products of type {productType}.");
            }

            _creators.Add(productType, validCreator);
        }
    }
}
