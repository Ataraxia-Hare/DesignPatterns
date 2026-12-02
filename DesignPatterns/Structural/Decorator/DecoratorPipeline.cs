using System;
using System.Threading;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A thread-safe, reusable recipe for stacking decorators: an ordered list of decorator factories that wraps a
    /// component in all of its decorators in one call. A stack no longer has to be written as nested constructor
    /// calls; it can be assembled at run time, for example from configuration, and the same recipe can decorate any
    /// number of components.
    /// </summary>
    /// <remarks>
    /// Each decorator is added as a factory, a delegate that receives the component to wrap and returns the decorated
    /// component. The component it receives is either the plain component or the stack that the factories added after
    /// it have built. Factories are typically lambdas that create a decorator derived from
    /// <see cref="Decorator{TComponent}"/> and capture the other arguments it needs, for example
    /// <c>pipeline.Add(notifier =&gt; new SmsNotifier(notifier, number))</c>. A factory can return the component it
    /// received to leave it undecorated, for example when the feature that the decorator stands for is switched off.
    /// <para>
    /// The first decorator that was added is the outermost one: it wraps all the others, so it sees each call first and
    /// each result last, while the decorator that was added last wraps the component directly. Adding the factories of
    /// <c>A</c>, <c>B</c> and <c>C</c> in this order and applying the pipeline to a component <c>x</c> therefore yields
    /// <c>A(B(C(x)))</c>, which reads in the order in which a call passes through the layers.
    /// </para>
    /// <para>
    /// <see cref="Apply"/> invokes every factory again, so each call creates new decorators; nothing is cached and the
    /// stacks of different components never share a decorator, even when the decorators hold state. Adding a factory
    /// affects only the components that are decorated afterwards, never the stacks that were built before. The pipeline
    /// never takes ownership of a component or a decorator and never disposes them.
    /// </para>
    /// <para>
    /// All members are thread-safe. <see cref="Add"/> publishes the extended list in one atomic step, so concurrent
    /// additions are never lost and a concurrent <see cref="Apply"/> uses either the list before or the list after an
    /// addition, never a partial one. <see cref="Apply"/> takes no lock. Factories are invoked outside of any lock and
    /// must support concurrent calls when the pipeline is shared between threads, and whether the decorators
    /// themselves are thread-safe depends on the decorators and their components.
    /// </para>
    /// </remarks>
    /// <typeparam name="TComponent">
    /// The type of the components that the pipeline decorates and that its factories return. It is typically an
    /// interface that the components and the decorators implement, so that the clients never see which decorators are
    /// in use.
    /// </typeparam>
    public sealed class DecoratorPipeline<TComponent> where TComponent : class
    {
        private readonly object _addLock = new object();
        private Func<TComponent, TComponent>[] _decoratorFactories = Array.Empty<Func<TComponent, TComponent>>();

        /// <summary>
        /// Gets the number of decorator factories that have been added to this pipeline.
        /// </summary>
        public int Count
        {
            get { return Volatile.Read(ref _decoratorFactories).Length; }
        }

        /// <summary>
        /// Adds a decorator factory behind the factories that were added before it, so that its decorator wraps the
        /// component more closely than theirs: the first factory added is the outermost, the last one added the
        /// innermost.
        /// </summary>
        /// <param name="decoratorFactory">
        /// A delegate that wraps the component it receives in a decorator and returns the decorated component, or the
        /// component itself to leave it undecorated. It is invoked on every call of <see cref="Apply"/> and must not
        /// return <see langword="null"/>.
        /// </param>
        /// <returns>This pipeline, so that calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="decoratorFactory"/> is <see langword="null"/>.</exception>
        public DecoratorPipeline<TComponent> Add(Func<TComponent, TComponent> decoratorFactory)
        {
            var validDecoratorFactory = decoratorFactory ?? throw new ArgumentNullException(nameof(decoratorFactory));

            lock (_addLock)
            {
                var current = _decoratorFactories;
                var extended = new Func<TComponent, TComponent>[current.Length + 1];
                Array.Copy(current, extended, current.Length);
                extended[current.Length] = validDecoratorFactory;
                Volatile.Write(ref _decoratorFactories, extended);
            }

            return this;
        }

        /// <summary>
        /// Wraps the specified component in the decorators of this pipeline by invoking the factories from the last
        /// one added to the first, each with the result of the previous one.
        /// </summary>
        /// <param name="component">The component to decorate. It is not modified.</param>
        /// <returns>
        /// The decorated component, which is the result of the factory that was added first. It is
        /// <paramref name="component"/> itself if the pipeline is empty or no factory decorated it.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="component"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">
        /// A decorator factory returned <see langword="null"/>. The message names its position in the pipeline.
        /// </exception>
        /// <remarks>
        /// Exceptions thrown by a factory are not caught: they propagate to the caller, the factories that have not run
        /// yet are skipped and the decorators created so far are discarded. The pipeline itself is not affected.
        /// </remarks>
        public TComponent Apply(TComponent component)
        {
            var decorated = component ?? throw new ArgumentNullException(nameof(component));
            var decoratorFactories = Volatile.Read(ref _decoratorFactories);

            for (var index = decoratorFactories.Length - 1; index >= 0; index--)
            {
                decorated = decoratorFactories[index](decorated);
                if (decorated == null)
                {
                    throw new InvalidOperationException(
                        $"The decorator factory at index {index} of the pipeline returned null.");
                }
            }

            return decorated;
        }
    }
}
