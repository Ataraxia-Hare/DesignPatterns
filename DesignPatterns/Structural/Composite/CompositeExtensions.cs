using System;
using System.Collections.Generic;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// Provides traversal operations for components that implement <see cref="IComposite{TComponent}"/>.
    /// </summary>
    /// <remarks>
    /// These operations use iterative depth-first traversal, so traversing a deep hierarchy does not use the call
    /// stack. Components shared between composites are visited once for each path that reaches them. The hierarchy
    /// must be acyclic, and modifying it while a traversal is in progress has unspecified results. Each traversal
    /// descends into nodes that implement <c>IComposite&lt;TComponent&gt;</c> for the requested component type. To
    /// visit children of unrelated types in a mixed hierarchy, traverse the root as <c>IComposite&lt;object&gt;</c>.
    /// </remarks>
    public static class CompositeExtensions
    {
        /// <summary>
        /// Gets the descendants of the specified composite in depth-first pre-order.
        /// </summary>
        /// <typeparam name="TComponent">The type of the components in the hierarchy.</typeparam>
        /// <param name="composite">The composite whose descendants to visit.</param>
        /// <returns>
        /// The components below <paramref name="composite"/>, in depth-first pre-order. The composite itself is not
        /// included.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="composite"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// This method validates <paramref name="composite"/> immediately, before it returns the lazy sequence. A shared
        /// component appears once for each path that reaches it. The hierarchy must be acyclic.
        /// </remarks>
        public static IEnumerable<TComponent> Descendants<TComponent>(this IComposite<TComponent> composite)
            where TComponent : class
        {
            var validComposite = composite ?? throw new ArgumentNullException(nameof(composite));
            return EnumerateDescendants(validComposite);
        }

        /// <summary>
        /// Gets the descendants of the specified composite in depth-first pre-order, together with their depths.
        /// </summary>
        /// <typeparam name="TComponent">The type of the components in the hierarchy.</typeparam>
        /// <param name="composite">The composite whose descendants to visit.</param>
        /// <returns>
        /// The components below <paramref name="composite"/> in depth-first pre-order, paired with their depths.
        /// Direct children have depth 1. The composite itself is not included.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="composite"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// This method validates <paramref name="composite"/> immediately, before it returns the lazy sequence. A shared
        /// component appears once for each path that reaches it. The hierarchy must be acyclic.
        /// </remarks>
        public static IEnumerable<(TComponent Component, int Depth)> DescendantsWithDepth<TComponent>(
            this IComposite<TComponent> composite)
            where TComponent : class
        {
            var validComposite = composite ?? throw new ArgumentNullException(nameof(composite));
            return EnumerateDescendantsWithDepth(validComposite);
        }

        private static IEnumerable<TComponent> EnumerateDescendants<TComponent>(
            IComposite<TComponent> composite)
            where TComponent : class
        {
            foreach (var (component, _) in EnumerateDescendantsWithDepth(composite))
            {
                yield return component;
            }
        }

        private static IEnumerable<(TComponent Component, int Depth)> EnumerateDescendantsWithDepth<TComponent>(
            IComposite<TComponent> composite)
            where TComponent : class
        {
            var pending = new Stack<(TComponent Component, int Depth)>();
            PushChildrenInReverseOrder(composite, 1, pending);

            while (pending.Count > 0)
            {
                var (component, depth) = pending.Pop();
                yield return (component, depth);

                if (component is IComposite<TComponent> childComposite)
                {
                    PushChildrenInReverseOrder(childComposite, depth + 1, pending);
                }
            }
        }

        private static void PushChildrenInReverseOrder<TComponent>(
            IComposite<TComponent> composite,
            int depth,
            Stack<(TComponent Component, int Depth)> pending)
            where TComponent : class
        {
            var children = composite.Children;
            for (var index = children.Count - 1; index >= 0; index--)
            {
                pending.Push((children[index], depth));
            }
        }
    }
}
