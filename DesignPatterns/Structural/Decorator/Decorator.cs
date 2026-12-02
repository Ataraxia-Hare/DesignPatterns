using System;
using System.Collections.Generic;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A generic base class for decorators in the Decorator pattern. A decorator wraps a component and implements the
    /// same interface as the component, so that it can be used wherever the component is expected. It forwards the
    /// calls it receives to the component and adds behavior before or after them. This attaches responsibilities to a
    /// single object at run time and lets them be combined by stacking decorators, without subclassing the component
    /// or changing the clients.
    /// </summary>
    /// <remarks>
    /// Derived classes implement the component interface and fulfil each of its members by delegating to
    /// <see cref="Component"/>, adding their own behavior around the call or instead of it. Because a decorator is
    /// itself a component, decorators can wrap other decorators: any number of them can be stacked, in any order, and
    /// the same kind of decorator can be applied more than once. The clients depend only on the component type and
    /// cannot tell a decorated component from a plain one.
    /// <para>
    /// The decorator wraps the instance that is passed to the constructor and does not copy it, so other code can keep
    /// using the undecorated component and several decorators can wrap the same component. The decorator never takes
    /// ownership of the component and never disposes it, so the lifetime of the component stays the responsibility of
    /// the caller; a decorator of a disposable component decides for itself whether disposing it also disposes the
    /// component.
    /// </para>
    /// <para>
    /// A decorated component is not identical to the component that it wraps, so code that relies on the identity of
    /// the component, such as a reference comparison or a dictionary keyed by component, must not be given a
    /// decorator. <see cref="Unwrap"/> returns the component at the bottom of a stack of decorators and
    /// <see cref="GetLayers"/> returns all the layers of the stack.
    /// </para>
    /// <para>
    /// This class holds no mutable state, so reading <see cref="Component"/> from multiple threads is safe. Whether the
    /// operations of a derived class are thread-safe depends only on the derived class and the component; the decorator
    /// does not add any synchronization of its own.
    /// </para>
    /// </remarks>
    /// <typeparam name="TComponent">
    /// The type of the component that the decorator wraps. It is typically an interface that the components and the
    /// decorators implement, so that decorators can wrap any component and each other. It can also be an abstract
    /// class, but a decorator of such a component has to derive from that class and cannot derive from this one; it
    /// implements <see cref="IDecorator{TComponent}"/> itself instead.
    /// </typeparam>
    public abstract class Decorator<TComponent> : IDecorator<TComponent> where TComponent : class
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Decorator{TComponent}"/> class that wraps the specified
        /// component.
        /// </summary>
        /// <param name="component">
        /// The component to decorate. It can be a plain component or another decorator, and it is wrapped as is and not
        /// copied.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="component"/> is <see langword="null"/>.</exception>
        protected Decorator(TComponent component)
        {
            Component = component ?? throw new ArgumentNullException(nameof(component));
        }

        /// <summary>
        /// Gets the component that this decorator forwards to. It is never <see langword="null"/> and does not change
        /// during the lifetime of the instance.
        /// </summary>
        protected TComponent Component { get; }

        /// <inheritdoc />
        TComponent IDecorator<TComponent>.Component
        {
            get { return Component; }
        }

        /// <summary>
        /// Gets the component at the bottom of a stack of decorators, the one that is not a decorator itself, by
        /// following <see cref="IDecorator{TComponent}.Component"/> from the specified component downwards.
        /// </summary>
        /// <param name="component">The outermost component of the stack, typically the one the clients use.</param>
        /// <returns>
        /// The component at the bottom of the stack; <paramref name="component"/> itself if it is not a decorator.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="component"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// A decorator in the stack returned <see langword="null"/> as its component.
        /// </exception>
        /// <remarks>
        /// Only decorators that implement <see cref="IDecorator{TComponent}"/> are looked through; any other
        /// implementation of <typeparamref name="TComponent"/> is treated as a component, even if it wraps another
        /// object. Specify <typeparamref name="TComponent"/> explicitly, for example
        /// <c>Decorator&lt;INotifier&gt;.Unwrap(notifier)</c>. The method walks the stack once and needs no allocation.
        /// </remarks>
        public static TComponent Unwrap(TComponent component)
        {
            var current = component ?? throw new ArgumentNullException(nameof(component));
            while (current is IDecorator<TComponent> decorator)
            {
                current = GetWrappedComponent(decorator);
            }

            return current;
        }

        /// <summary>
        /// Gets all the layers of a stack of decorators, from the specified component down to the component at the
        /// bottom of the stack.
        /// </summary>
        /// <param name="component">The outermost component of the stack, typically the one the clients use.</param>
        /// <returns>
        /// A read-only snapshot of the layers, ordered from the outermost to the innermost. The first element is
        /// <paramref name="component"/> and the last one is the component that <see cref="Unwrap"/> returns, so the
        /// list has a single element if <paramref name="component"/> is not a decorator.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="component"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// A decorator in the stack returned <see langword="null"/> as its component.
        /// </exception>
        /// <remarks>
        /// Like <see cref="Unwrap"/>, this method only looks through decorators that implement
        /// <see cref="IDecorator{TComponent}"/>. It is useful to inspect or print the structure of a stack, for example
        /// to check which decorators a pipeline has applied.
        /// </remarks>
        public static IReadOnlyList<TComponent> GetLayers(TComponent component)
        {
            var current = component ?? throw new ArgumentNullException(nameof(component));
            var layers = new List<TComponent> { current };
            while (current is IDecorator<TComponent> decorator)
            {
                current = GetWrappedComponent(decorator);
                layers.Add(current);
            }

            return layers.AsReadOnly();
        }

        private static TComponent GetWrappedComponent(IDecorator<TComponent> decorator)
        {
            var component = decorator.Component;
            if (component == null)
            {
                throw new InvalidOperationException(
                    $"The decorator {decorator.GetType()} returned null as its component.");
            }

            return component;
        }
    }
}
