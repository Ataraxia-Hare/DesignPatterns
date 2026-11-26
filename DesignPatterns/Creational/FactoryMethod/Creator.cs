using System;

namespace DesignPatterns.Creational
{
    /// <summary>
    /// A generic creator for the Factory Method pattern. It defines the operation for creating a product while letting
    /// derived classes decide which concrete product is instantiated by implementing the factory method
    /// <see cref="CreateProduct"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="Create"/> is a template method: it calls the factory method, verifies that a product was returned and
    /// calls <see cref="OnCreate"/> before handing the product to the caller. Derived classes can add operations of
    /// their own that obtain products through <see cref="Create"/>, so the code that uses a product never depends on a
    /// concrete product type.
    /// <para>
    /// This class holds no state and calls the factory method on every call of <see cref="Create"/>; it never caches
    /// products. Whether each call yields a distinct product is up to the factory method, and thread safety depends
    /// only on the derived class.
    /// </para>
    /// </remarks>
    /// <typeparam name="TProduct">
    /// The type of the product created by the factory method. It is typically an interface or an abstract class, so
    /// that clients do not depend on concrete products.
    /// </typeparam>
    public abstract class Creator<TProduct> where TProduct : class
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Creator{TProduct}"/> class.
        /// </summary>
        protected Creator()
        {
        }

        /// <summary>
        /// Creates a product by calling the factory method <see cref="CreateProduct"/>, then calls
        /// <see cref="OnCreate"/> with that product before returning it.
        /// </summary>
        /// <returns>The product created by the factory method.</returns>
        /// <exception cref="InvalidOperationException">
        /// The factory method returned <see langword="null"/>.
        /// </exception>
        public TProduct Create()
        {
            var product = CreateProduct();
            if (product == null)
            {
                throw new InvalidOperationException(
                    $"The factory method {GetType().FullName}.{nameof(CreateProduct)} returned null.");
            }

            OnCreate(product);
            return product;
        }

        /// <summary>
        /// The factory method. Derived classes implement it to instantiate the concrete product.
        /// </summary>
        /// <returns>The newly created product. It must not be <see langword="null"/>.</returns>
        protected abstract TProduct CreateProduct();

        /// <summary>
        /// Called for every product, right after it is returned by the factory method and before it is returned from
        /// <see cref="Create"/>. This method can be overridden in derived classes to provide custom initialization
        /// logic that applies to all products.
        /// </summary>
        /// <param name="product">The product that was just created by the factory method.</param>
        /// <remarks>
        /// If this method throws, the exception is propagated to the caller of <see cref="Create"/> and the product is
        /// discarded. The next call of <see cref="Create"/> starts over by calling the factory method again.
        /// </remarks>
        protected virtual void OnCreate(TProduct product)
        {
        }
    }
}
