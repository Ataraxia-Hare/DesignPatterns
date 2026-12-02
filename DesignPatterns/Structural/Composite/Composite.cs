using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace DesignPatterns.Structural
{
    /// <summary>
    /// A generic base class for the composite role of the Composite pattern. It composes components into tree
    /// structures that represent part-whole hierarchies: derived classes are components that are made up of other
    /// components, while this class takes care of managing the children and of keeping the hierarchy acyclic.
    /// </summary>
    /// <remarks>
    /// A derived class is a composite that also implements the component type, so it can hold leaves and other
    /// composites alike, for example <c>class Folder : Composite&lt;IFileSystemItem&gt;, IFileSystemItem</c>. The
    /// component type is usually an interface, because a class can only have one base class. The operations that all
    /// components share are declared on the component type and are implemented by the composite in terms of its
    /// <see cref="Children"/>, for example <c>public long Size =&gt; Children.Sum(child =&gt; child.Size);</c>, so that
    /// clients treat a single leaf and a whole hierarchy in the same way.
    /// <para>
    /// This class follows the safe variant of the pattern: <see cref="Add"/>, <see cref="Insert"/> and
    /// <see cref="Remove"/> exist on composites only, and leaves do not have to implement them. A client that needs to
    /// know whether a component has children asks whether it is an <see cref="IComposite{TComponent}"/>.
    /// </para>
    /// <para>
    /// Adding a child must leave the hierarchy acyclic: the child cannot be or contain this composite, and its own
    /// subtree must be acyclic. A non-null child can otherwise be added more than once and shared by several
    /// composites. A derived class that needs a stricter structure, for example
    /// components with a single parent, enforces it in <see cref="OnChildAdding"/>. Components are compared by
    /// reference, so <see cref="Contains"/>, <see cref="Remove"/> and the check for cycles ignore any override of
    /// <see cref="object.Equals(object)"/>. The check for cycles visits the whole hierarchy below the added component
    /// without using recursion, so it works for hierarchies of any depth and takes time proportional to their size.
    /// </para>
    /// <para>
    /// The protected hooks <see cref="OnChildAdding"/>, <see cref="OnChildAdded"/> and <see cref="OnChildRemoved"/>
    /// let a derived class react to changes of its children, for example to keep a reference from each child to its
    /// parent or to invalidate cached values. A composite can be modified from <see cref="OnChildAdded"/> and
    /// <see cref="OnChildRemoved"/>, because it is consistent whenever they run.
    /// </para>
    /// <para>
    /// A composite does not lock, so modifying it must not overlap with any other access from another thread. Reading
    /// a hierarchy that is not being modified from several threads at the same time is safe.
    /// </para>
    /// </remarks>
    /// <typeparam name="TComponent">
    /// The type of the components that make up the hierarchy. It is usually an interface that the leaves and the
    /// derived composite classes implement.
    /// </typeparam>
    public abstract class Composite<TComponent> : IComposite<TComponent>
        where TComponent : class
    {
        private readonly List<TComponent> _children = new List<TComponent>();
        private readonly ReadOnlyCollection<TComponent> _readOnlyChildren;

        /// <summary>
        /// Initializes a new instance of the <see cref="Composite{TComponent}"/> class without any children.
        /// </summary>
        protected Composite()
        {
            _readOnlyChildren = new ReadOnlyCollection<TComponent>(_children);
        }

        /// <summary>
        /// Gets the children of this composite, in the order in which they are held.
        /// </summary>
        /// <value>
        /// A read-only view of the children. The view is live: it reflects every later change of the composite, so a
        /// client that needs a stable sequence while the composite can change must copy it.
        /// </value>
        public IReadOnlyList<TComponent> Children
        {
            get { return _readOnlyChildren; }
        }

        /// <summary>
        /// Adds a child at the end of this composite.
        /// </summary>
        /// <param name="child">The component to add.</param>
        /// <exception cref="ArgumentNullException"><paramref name="child"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="child"/> is this composite, contains it, or already contains a cycle.
        /// </exception>
        /// <remarks>
        /// See <see cref="Insert"/> for the order of the checks and the hooks, and for what happens if this method
        /// throws.
        /// </remarks>
        public void Add(TComponent child)
        {
            Insert(_children.Count, child);
        }

        /// <summary>
        /// Inserts a child at the specified position of this composite.
        /// </summary>
        /// <param name="index">
        /// The zero-based position of the new child. The children from that position on move up by one. It can be
        /// equal to the number of children, which adds the child at the end.
        /// </param>
        /// <param name="child">The component to insert.</param>
        /// <exception cref="ArgumentNullException"><paramref name="child"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="index"/> is negative or greater than the number of children.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="child"/> is this composite, contains it, or already contains a cycle.
        /// </exception>
        /// <remarks>
        /// The arguments are checked first. Then <see cref="OnChildAdding"/> is called, which can still reject the
        /// child, the child is inserted, and <see cref="OnChildAdded"/> is called. If the arguments are invalid or
        /// <see cref="OnChildAdding"/> throws, the composite is left unchanged and <see cref="OnChildAdded"/> is not
        /// called. An exception thrown by <see cref="OnChildAdded"/> is propagated, but the child stays inserted.
        /// </remarks>
        public void Insert(int index, TComponent child)
        {
            var validChild = child ?? throw new ArgumentNullException(nameof(child));

            if (index < 0 || index > _children.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(index),
                    index,
                    $"The index must be between 0 and the number of children ({_children.Count}), inclusive.");
            }

            if (WouldIntroduceCycle(validChild))
            {
                throw new ArgumentException(
                    "Adding the component would make the hierarchy cyclic.",
                    nameof(child));
            }

            OnChildAdding(validChild);
            _children.Insert(index, validChild);
            OnChildAdded(validChild);
        }

        /// <summary>
        /// Removes a child from this composite.
        /// </summary>
        /// <param name="child">The component to remove.</param>
        /// <returns>
        /// <see langword="true"/> if <paramref name="child"/> was a child of this composite and has been removed;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="child"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Only direct children are removed. If the component has been added more than once, only its first occurrence
        /// is removed. <see cref="OnChildRemoved"/> is called after the child has been removed. If it throws, the
        /// exception is propagated, but the child stays removed.
        /// </remarks>
        public bool Remove(TComponent child)
        {
            var validChild = child ?? throw new ArgumentNullException(nameof(child));

            var index = IndexOfReference(validChild);
            if (index < 0)
            {
                return false;
            }

            _children.RemoveAt(index);
            OnChildRemoved(validChild);
            return true;
        }

        /// <summary>
        /// Removes all children from this composite.
        /// </summary>
        /// <remarks>
        /// The children are removed one at a time, from the last to the first, and <see cref="OnChildRemoved"/> is
        /// called for each of them right after it has been removed, so the composite is consistent whenever the hook
        /// runs. The hook is not called if there are no children. If it throws, the exception is propagated and the
        /// children that have not been removed yet stay in the composite. The removed children are neither modified
        /// nor disposed.
        /// </remarks>
        public void Clear()
        {
            while (_children.Count > 0)
            {
                var lastIndex = _children.Count - 1;
                var child = _children[lastIndex];

                _children.RemoveAt(lastIndex);
                OnChildRemoved(child);
            }
        }

        /// <summary>
        /// Determines whether a component is a child of this composite.
        /// </summary>
        /// <param name="child">The component to look for.</param>
        /// <returns>
        /// <see langword="true"/> if <paramref name="child"/> is a child of this composite; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="child"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Only direct children are considered, and the same instance is looked for, whatever
        /// <see cref="object.Equals(object)"/> of the components returns.
        /// </remarks>
        public bool Contains(TComponent child)
        {
            var validChild = child ?? throw new ArgumentNullException(nameof(child));

            return IndexOfReference(validChild) >= 0;
        }

        /// <summary>
        /// Called before a child is inserted, after the arguments have been checked. This method can be overridden in
        /// derived classes to reject a child, for example one that already belongs to another composite.
        /// </summary>
        /// <param name="child">
        /// The component that is about to be inserted. It is not <see langword="null"/> and does not create a cycle.
        /// </param>
        /// <remarks>
        /// Throw an exception to reject the child. It is propagated to the caller of <see cref="Add"/> or
        /// <see cref="Insert"/>, the composite is left unchanged and <see cref="OnChildAdded"/> is not called. This
        /// method must only validate: it must not modify this composite or the hierarchy below the child, because the
        /// checks that have been made would no longer hold. Do the bookkeeping in <see cref="OnChildAdded"/>. The
        /// default implementation does nothing.
        /// </remarks>
        protected virtual void OnChildAdding(TComponent child)
        {
        }

        /// <summary>
        /// Called after a child has been inserted. This method can be overridden in derived classes to react to the
        /// new child, for example to set its parent or to invalidate a cached value.
        /// </summary>
        /// <param name="child">The component that has been inserted.</param>
        /// <remarks>
        /// The child is already one of the <see cref="Children"/> and the composite is consistent, so the method can
        /// use or modify the composite. It should not throw: an exception is propagated to the caller of
        /// <see cref="Add"/> or <see cref="Insert"/>, but the child stays inserted. Use
        /// <see cref="OnChildAdding"/> to reject a child. The default implementation does nothing.
        /// </remarks>
        protected virtual void OnChildAdded(TComponent child)
        {
        }

        /// <summary>
        /// Called after a child has been removed by <see cref="Remove"/> or <see cref="Clear"/>. This method can be
        /// overridden in derived classes to react to the removal, for example to reset the parent of the child or to
        /// invalidate a cached value.
        /// </summary>
        /// <param name="child">The component that has been removed.</param>
        /// <remarks>
        /// One occurrence of the child has been removed; other occurrences may remain. The method can use or modify
        /// the composite. An exception is propagated to the caller, but does not undo the removal.
        /// The default implementation does nothing.
        /// </remarks>
        protected virtual void OnChildRemoved(TComponent child)
        {
        }

        private int IndexOfReference(TComponent child)
        {
            for (var index = 0; index < _children.Count; index++)
            {
                if (ReferenceEquals(_children[index], child))
                {
                    return index;
                }
            }

            return -1;
        }

        private bool WouldIntroduceCycle(TComponent component)
        {
            if (ReferenceEquals(component, this))
            {
                return true;
            }

            // Covariance lets us follow even a child whose own component type is wider than TComponent.
            if (!(component is IComposite<object> root))
            {
                return false;
            }

            var children = root.Children;
            if (children.Count == 0)
            {
                return false;
            }

            var path = new HashSet<object>(ReferenceComparer.Instance) { root };
            var completed = new HashSet<object>(ReferenceComparer.Instance);
            var pending = new Stack<(IComposite<object> Node, IReadOnlyList<object> Children, int Index)>();
            pending.Push((root, children, 0));

            while (pending.Count > 0)
            {
                var (node, items, index) = pending.Pop();
                if (index == items.Count)
                {
                    path.Remove(node);
                    completed.Add(node);
                    continue;
                }

                pending.Push((node, items, index + 1));
                var child = items[index];
                if (ReferenceEquals(child, this))
                {
                    return true;
                }

                if (child is IComposite<object> composite && !completed.Contains(composite))
                {
                    // Reaching an ancestor closes a cycle; reaching a completed node only shares a subtree.
                    if (!path.Add(composite))
                    {
                        return true;
                    }

                    pending.Push((composite, composite.Children, 0));
                }
            }

            return false;
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            bool IEqualityComparer<object>.Equals(object? x, object? y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(object obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }
    }
}
