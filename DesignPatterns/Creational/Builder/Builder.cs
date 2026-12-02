using System;

namespace DesignPatterns.Creational
{
    /// <summary>
    /// A generic base class for the Builder pattern. It separates the construction of a complex product from its
    /// representation: derived classes provide the steps that supply the parts of the product, while this class takes
    /// care of the life cycle that all builders share, as described by <see cref="IBuilder{TProduct}"/>.
    /// </summary>
    /// <remarks>
    /// A builder keeps the parts supplied so far until <see cref="Build"/> completes the product. A derived class can
    /// hold the parts in one of two ways:
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// In the product itself. The steps modify <see cref="Product"/>, which <see cref="CreateProduct"/> creates the
    /// first time it is needed, and <see cref="OnBuild"/> validates and finalizes it.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// In fields of the builder. The steps only store the parts, and <see cref="CreateProduct"/> assembles the product
    /// from them when <see cref="Build"/> is called, which suits immutable products. <see cref="OnReset"/> clears the
    /// fields afterwards.
    /// </description>
    /// </item>
    /// </list>
    /// <para>
    /// The steps themselves are not part of this class, because they depend on the product. Declare them on the
    /// derived class, typically returning the builder itself to allow chained calls, or in an interface that extends
    /// <see cref="IBuilder{TProduct}"/> so that a director can drive builders that create different representations.
    /// </para>
    /// <para>
    /// A builder holds the state of the product under construction, so an instance must not be shared between threads
    /// without external synchronization.
    /// </para>
    /// </remarks>
    /// <typeparam name="TProduct">The type of the product built by the builder.</typeparam>
    public abstract class Builder<TProduct> : IBuilder<TProduct> where TProduct : class
    {
        private TProduct? _product;

        /// <summary>
        /// Initializes a new instance of the <see cref="Builder{TProduct}"/> class.
        /// </summary>
        protected Builder()
        {
        }

        /// <summary>
        /// Gets the product under construction. It is created by <see cref="CreateProduct"/> the first time it is
        /// needed, and stays the same until <see cref="Build"/> or <see cref="Reset"/> is called.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// The product had to be created and <see cref="CreateProduct"/> returned <see langword="null"/>.
        /// </exception>
        protected TProduct Product
        {
            get { return GetOrCreateProduct(); }
        }

        /// <summary>
        /// Completes the product and returns it. The product under construction is used if the steps have created
        /// one, otherwise <see cref="CreateProduct"/> creates it first. Then <see cref="OnBuild"/> is called with the
        /// product, and the builder is reset, so the next product is built from scratch.
        /// </summary>
        /// <returns>The finished product.</returns>
        /// <exception cref="InvalidOperationException">
        /// The parts supplied so far do not form a valid product, as reported by <see cref="CreateProduct"/> or
        /// <see cref="OnBuild"/>, or <see cref="CreateProduct"/> returned <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// If this method throws, the builder is left as it was before the call, so the missing parts can be supplied
        /// and the product can be built again. <see cref="OnReset"/> is not called in that case.
        /// </remarks>
        public TProduct Build()
        {
            var previous = _product;
            var product = GetOrCreateProduct();
            try
            {
                OnBuild(product);
            }
            catch
            {
                _product = previous;
                throw;
            }

            Reset();
            return product;
        }

        /// <summary>
        /// Discards the product under construction and calls <see cref="OnReset"/> to let the derived class discard
        /// the parts it keeps itself. Nothing is created: the next product is created when it is first needed.
        /// </summary>
        public void Reset()
        {
            _product = null;
            OnReset();
        }

        /// <summary>
        /// The factory method that creates a product. Derived classes implement it to instantiate the product, either
        /// empty so that the steps can fill it in through <see cref="Product"/>, or complete from the parts they keep.
        /// </summary>
        /// <returns>The newly created product. It must not be <see langword="null"/>.</returns>
        /// <remarks>
        /// This method is called once per product, when the product is first needed, and it must not use
        /// <see cref="Product"/>. A derived class that keeps the parts in its own fields throws
        /// <see cref="InvalidOperationException"/> from here if they are not enough to create a valid product.
        /// </remarks>
        protected abstract TProduct CreateProduct();

        /// <summary>
        /// Called with the product right before <see cref="Build"/> returns it. This method can be overridden in
        /// derived classes to validate that the parts supplied so far form a valid product, and to finalize the
        /// product, for example by sealing it.
        /// </summary>
        /// <param name="product">The product that is about to be returned. It is also available as
        /// <see cref="Product"/>.</param>
        /// <remarks>
        /// Throw <see cref="InvalidOperationException"/> to reject an incomplete product. The exception is propagated
        /// to the caller of <see cref="Build"/>, and the builder keeps the parts supplied so far.
        /// </remarks>
        protected virtual void OnBuild(TProduct product)
        {
        }

        /// <summary>
        /// Called by <see cref="Reset"/>, and by <see cref="Build"/> after it has completed the product. This method
        /// can be overridden in derived classes to discard the parts that they keep in their own fields.
        /// </summary>
        protected virtual void OnReset()
        {
        }

        private TProduct GetOrCreateProduct()
        {
            if (_product != null)
            {
                return _product;
            }

            var product = CreateProduct();
            if (product == null)
            {
                throw new InvalidOperationException(
                    $"The factory method {GetType().FullName}.{nameof(CreateProduct)} returned null.");
            }

            _product = product;
            return product;
        }
    }
}
