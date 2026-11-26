using System;

namespace DesignPatterns.Creational
{
    /// <summary>
    /// Defines a builder that assembles a product step by step and hands out the finished product.
    /// </summary>
    /// <remarks>
    /// The steps that supply the parts of a product depend on the product, so they are not part of this interface.
    /// Declare them on the concrete builder, or in a dedicated interface that extends this one so that a director can
    /// drive builders that create different representations. This interface only describes the life cycle that all
    /// builders share, which lets callers finish or discard a product without knowing how it is assembled.
    /// </remarks>
    /// <typeparam name="TProduct">The type of the product built by the builder.</typeparam>
    public interface IBuilder<out TProduct>
    {
        /// <summary>
        /// Completes the product from the parts supplied so far and returns it. Afterwards, the builder is reset, so
        /// the next product is built from scratch and independently of the returned one.
        /// </summary>
        /// <returns>The finished product.</returns>
        /// <exception cref="InvalidOperationException">
        /// The parts supplied so far do not form a valid product.
        /// </exception>
        TProduct Build();

        /// <summary>
        /// Discards the parts supplied so far, so the next product is built from scratch.
        /// </summary>
        void Reset();
    }
}
