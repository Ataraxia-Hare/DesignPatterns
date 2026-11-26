using System;

namespace DesignPatterns.Creational
{
    /// <summary>
    /// A generic creator for the Factory Method pattern whose factory method receives a parameter that tells it which
    /// product to create. Derived classes decide which concrete product is instantiated for a given parameter by
    /// implementing the factory method <see cref="CreateProduct"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="Create"/> is a template method: it calls the factory method with the parameter it was given, verifies
    /// that a product was returned and calls <see cref="OnCreate"/> before handing the product to the caller. Use
    /// <see cref="Creator{TProduct}"/> instead when the product does not depend on a parameter.
    /// <para>
    /// The parameter is passed to the factory method unchanged and is not validated here. The factory method decides
    /// which values it supports and, for example, throws an <see cref="ArgumentOutOfRangeException"/> for any other
    /// value; such an exception is propagated to the caller of <see cref="Create"/>.
    /// </para>
    /// <para>
    /// This class holds no state and calls the factory method on every call of <see cref="Create"/>; it never caches
    /// products. Whether each call yields a distinct product is up to the factory method, and thread safety depends
    /// only on the derived class.
    /// </para>
    /// </remarks>
    /// <typeparam name="TParameter">
    /// The type of the parameter that is passed to the factory method. It is typically an enumeration or another value
    /// that identifies the kind of product to create.
    /// </typeparam>
    /// <typeparam name="TProduct">
    /// The type of the product created by the factory method. It is typically an interface or an abstract class, so
    /// that clients do not depend on concrete products.
    /// </typeparam>
    public abstract class ParameterizedCreator<TParameter, TProduct> where TProduct : class
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ParameterizedCreator{TParameter, TProduct}"/> class.
        /// </summary>
        protected ParameterizedCreator()
        {
        }

        /// <summary>
        /// Creates a product for the specified parameter by calling the factory method <see cref="CreateProduct"/>,
        /// then calls <see cref="OnCreate"/> with that product before returning it.
        /// </summary>
        /// <param name="parameter">
        /// The parameter that tells the factory method which product to create. It is passed to the factory method
        /// unchanged.
        /// </param>
        /// <returns>The product created by the factory method.</returns>
        /// <exception cref="InvalidOperationException">
        /// The factory method returned <see langword="null"/>.
        /// </exception>
        public TProduct Create(TParameter parameter)
        {
            var product = CreateProduct(parameter);
            if (product == null)
            {
                throw new InvalidOperationException(
                    $"The factory method {GetType().FullName}.{nameof(CreateProduct)} returned null.");
            }

            OnCreate(product);
            return product;
        }

        /// <summary>
        /// The factory method. Derived classes implement it to instantiate the concrete product for the specified
        /// parameter.
        /// </summary>
        /// <param name="parameter">The parameter that tells the factory method which product to create.</param>
        /// <returns>The newly created product. It must not be <see langword="null"/>.</returns>
        protected abstract TProduct CreateProduct(TParameter parameter);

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
