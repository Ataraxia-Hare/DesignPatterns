using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="Composite{TComponent}"/>.
/// </summary>
/// <remarks>
/// Every test builds its own hierarchy, so the tests are independent of each other and of the test execution order. The
/// fixtures implement a small component type, <c>IItem</c>: <c>Leaf</c> is a leaf, <c>Group</c> is a composite whose
/// weight is the sum of the weights of its children, and <c>RecordingGroup</c> is a group that records every hook call
/// together with the children it holds at that moment. <see cref="Composite{TComponent}"/> does not lock, so the only
/// concurrent scenario covered is reading a hierarchy that is not being modified.
/// </remarks>
public class CompositeTests
{
    private const int ConcurrentThreadCount = 16;
    private const int DeepHierarchyDepth = 100_000;

    /// <summary>
    /// Verifies that a new composite has no children.
    /// </summary>
    [Fact]
    public void Children_IsEmpty_ForNewComposite()
    {
        var group = new Group("root");

        Assert.Empty(group.Children);
    }

    /// <summary>
    /// Verifies that children are held in the order in which they were added, and that leaves and composites can be
    /// mixed.
    /// </summary>
    [Fact]
    public void Add_AppendsChildren_InOrder()
    {
        var group = new Group("root");
        var first = new Leaf("a");
        var second = new Group("b");
        var third = new Leaf("c");

        group.Add(first);
        group.Add(second);
        group.Add(third);

        Assert.Equal([first, second, third], group.Children);
    }

    /// <summary>
    /// Verifies that <c>Children</c> is a live view, so a reference obtained earlier reflects later changes.
    /// </summary>
    [Fact]
    public void Children_ReflectsLaterChanges_WhenObtainedBeforeThem()
    {
        var group = new Group("root");
        var children = group.Children;

        group.Add(new Leaf("a"));

        Assert.Equal(new[] { "a" }, NamesOf(children));

        group.Clear();

        Assert.Empty(children);
    }

    /// <summary>
    /// Verifies that the children cannot be modified through the returned view, not even by casting it to a collection
    /// interface, so every change goes through the composite and its hooks.
    /// </summary>
    [Fact]
    public void Children_CannotBeModified_ThroughTheReturnedView()
    {
        var group = new Group("root");
        group.Add(new Leaf("a"));

        var list = Assert.IsAssignableFrom<IList<IItem>>(group.Children);

        Assert.Throws<NotSupportedException>(() => list.Add(new Leaf("b")));
        Assert.Throws<NotSupportedException>(() => list.RemoveAt(0));
        Assert.Throws<NotSupportedException>(() => list.Clear());
        Assert.Equal(new[] { "a" }, NamesOf(group.Children));
    }

    /// <summary>
    /// Verifies that composites can be nested and that an operation declared on the component type treats a leaf, a
    /// composite and a whole hierarchy in the same way.
    /// </summary>
    [Fact]
    public void Add_BuildsHierarchy_ThatClientsTreatUniformly()
    {
        var root = new Group("root");
        var folder = new Group("folder");
        root.Add(new Leaf("a", 2));
        root.Add(folder);
        folder.Add(new Leaf("b", 3));
        folder.Add(new Leaf("c", 4));

        var leaf = root.Children[0];
        IItem hierarchy = root;

        Assert.Equal(2, leaf.Weight);
        Assert.Equal(7, folder.Weight);
        Assert.Equal(9, hierarchy.Weight);
    }

    /// <summary>
    /// Verifies that a null child is rejected before anything is changed or any hook is called.
    /// </summary>
    [Fact]
    public void Add_ThrowsArgumentNullException_WhenChildIsNull()
    {
        var group = new RecordingGroup("root");

        Assert.Throws<ArgumentNullException>("child", () => group.Add(null!));
        Assert.Throws<ArgumentNullException>("child", () => group.Insert(0, null!));

        Assert.Empty(group.Children);
        Assert.Empty(group.Calls);
    }

    /// <summary>
    /// Verifies that the same component can be added more than once, because the base class only enforces what it
    /// needs for a consistent hierarchy.
    /// </summary>
    [Fact]
    public void Add_AllowsSameComponent_MoreThanOnce()
    {
        var group = new Group("root");
        var leaf = new Leaf("a");

        group.Add(leaf);
        group.Add(leaf);

        Assert.Equal(2, group.Children.Count);
        Assert.Same(leaf, group.Children[0]);
        Assert.Same(leaf, group.Children[1]);
    }

    /// <summary>
    /// Verifies that a component can be shared by several composites, so a hierarchy can be a directed acyclic graph
    /// rather than a strict tree, and that the shared component counts once for every path that leads to it.
    /// </summary>
    [Fact]
    public void Add_AllowsComponent_ToBeSharedBetweenComposites()
    {
        var shared = new Group("shared");
        shared.Add(new Leaf("x", 5));
        var left = new Group("left");
        var right = new Group("right");
        var root = new Group("root");

        left.Add(shared);
        right.Add(shared);
        root.Add(left);
        root.Add(right);

        Assert.Equal(10, root.Weight);
    }

    /// <summary>
    /// Verifies that <c>Insert</c> places the child at the requested position and moves the following children up,
    /// including the position right after the last child.
    /// </summary>
    [Fact]
    public void Insert_PlacesChild_AtTheRequestedPosition()
    {
        var group = new Group("root");
        group.Add(new Leaf("a"));
        group.Add(new Leaf("b"));

        group.Insert(0, new Leaf("first"));
        group.Insert(2, new Leaf("middle"));
        group.Insert(group.Children.Count, new Leaf("last"));

        Assert.Equal(new[] { "first", "a", "middle", "b", "last" }, NamesOf(group.Children));
    }

    /// <summary>
    /// Verifies that a position before the first child or beyond the end is rejected before anything is changed or any
    /// hook is called.
    /// </summary>
    [Fact]
    public void Insert_ThrowsArgumentOutOfRangeException_WhenIndexIsOutOfRange()
    {
        var group = new RecordingGroup("root");
        group.Add(new Leaf("a"));
        group.Calls.Clear();

        var negative = Assert.Throws<ArgumentOutOfRangeException>("index", () => group.Insert(-1, new Leaf("b")));
        var tooLarge = Assert.Throws<ArgumentOutOfRangeException>("index", () => group.Insert(2, new Leaf("c")));

        Assert.Equal(-1, negative.ActualValue);
        Assert.Equal(2, tooLarge.ActualValue);
        Assert.Equal(new[] { "a" }, NamesOf(group.Children));
        Assert.Empty(group.Calls);
    }

    /// <summary>
    /// Verifies that a composite cannot be added to itself.
    /// </summary>
    [Fact]
    public void Add_ThrowsArgumentException_WhenChildIsTheCompositeItself()
    {
        var group = new RecordingGroup("root");

        Assert.Throws<ArgumentException>("child", () => group.Add(group));

        Assert.Empty(group.Children);
        Assert.Empty(group.Calls);
    }

    /// <summary>
    /// Verifies that a composite cannot be added to one of its own children.
    /// </summary>
    [Fact]
    public void Add_ThrowsArgumentException_WhenChildContainsTheComposite()
    {
        var parent = new Group("parent");
        var child = new RecordingGroup("child");
        parent.Add(child);

        Assert.Throws<ArgumentException>("child", () => child.Add(parent));

        Assert.Empty(child.Children);
        Assert.Empty(child.Calls);
    }

    /// <summary>
    /// Verifies that a cycle is found however many levels lie between the composite and the component that contains
    /// it, for both <c>Add</c> and <c>Insert</c>.
    /// </summary>
    [Fact]
    public void Add_ThrowsArgumentException_WhenChildContainsTheCompositeIndirectly()
    {
        var top = new Group("top");
        var middle = new Group("middle");
        var bottom = new RecordingGroup("bottom");
        top.Add(middle);
        middle.Add(bottom);

        Assert.Throws<ArgumentException>("child", () => bottom.Add(top));
        Assert.Throws<ArgumentException>("child", () => bottom.Insert(0, middle));

        Assert.Empty(bottom.Children);
        Assert.Empty(bottom.Calls);
    }

    /// <summary>
    /// Verifies that a cycle is found in a hierarchy in which a composite can be reached along several paths.
    /// </summary>
    [Fact]
    public void Add_ThrowsArgumentException_WhenCycleRunsThroughSharedComposite()
    {
        var root = new Group("root");
        var left = new Group("left");
        var right = new Group("right");
        var shared = new Group("shared");
        root.Add(left);
        root.Add(right);
        left.Add(shared);
        right.Add(shared);

        Assert.Throws<ArgumentException>("child", () => shared.Add(root));

        Assert.Empty(shared.Children);
    }

    /// <summary>
    /// Verifies that a cycle is found even if it runs through a composite that is not derived from the base class,
    /// because every <c>IComposite</c> is searched.
    /// </summary>
    [Fact]
    public void Add_ThrowsArgumentException_WhenCycleRunsThroughCustomComposite()
    {
        var group = new Group("root");
        var foreign = new ForeignComposite("foreign");
        foreign.Members.Add(group);

        Assert.Throws<ArgumentException>("child", () => group.Add(foreign));

        Assert.Empty(group.Children);
    }

    /// <summary>
    /// Verifies that inserting a subtree with an existing cycle is rejected before the insertion hooks run, even
    /// when the receiving composite is not part of that cycle.
    /// </summary>
    [Fact]
    public void Insert_RejectsCycle_InsideCustomSubtree()
    {
        var group = new RecordingGroup("root");
        var existing = new Leaf("existing");
        group.Add(existing);
        group.Calls.Clear();
        var foreign = new ForeignComposite("foreign");
        var nested = new ForeignComposite("nested");
        foreign.Members.Add(nested);
        nested.Members.Add(foreign);

        Assert.Throws<ArgumentException>("child", () => group.Insert(0, foreign));

        Assert.Same(existing, Assert.Single(group.Children));
        Assert.Empty(group.Calls);
    }

    /// <summary>
    /// Verifies that a component holding children of a wider type is checked for a path back to the receiver.
    /// </summary>
    [Fact]
    public void Add_ChecksForCycles_WhenChildHoldsObjects()
    {
        var group = new RecordingGroup("root");
        var mixed = new ObjectGroup();
        mixed.Add(new object());
        group.Add(mixed);
        Assert.True(group.Remove(mixed));

        mixed.Add(group);
        group.Calls.Clear();
        Assert.Throws<ArgumentException>("child", () => group.Add(mixed));

        Assert.Empty(group.Children);
        Assert.Empty(group.Calls);
    }

    /// <summary>
    /// Verifies that revisiting a completed subtree by another path is not a cycle.
    /// </summary>
    [Fact]
    public void Add_AcceptsSubtree_WithSharedDescendants()
    {
        var group = new Group("root");
        var shared = new Group("shared");
        shared.Add(new Leaf("leaf"));
        var branch = new Group("branch");
        branch.Add(shared);
        var subtree = new Group("subtree");
        subtree.Add(shared);
        subtree.Add(branch);

        group.Add(subtree);

        Assert.Equal(2, group.Weight);
    }

    /// <summary>
    /// Verifies that the check for cycles compares components by reference: distinct components that are equal
    /// according to their <c>Equals</c> are neither mistaken for the composite nor skipped as already visited.
    /// </summary>
    [Fact]
    public void Add_ComparesByReference_WhenCheckingForCycles()
    {
        var root = new EqualGroup();
        var first = new EqualGroup();
        var second = new EqualGroup();
        var inner = new EqualGroup();

        root.Add(first);
        root.Add(second);
        second.Add(inner);

        Assert.Throws<ArgumentException>("child", () => inner.Add(root));
        Assert.Empty(inner.Children);
    }

    /// <summary>
    /// Verifies that a cycle is found in a very deep hierarchy without overflowing the stack, which a recursive search
    /// could not guarantee.
    /// </summary>
    [Fact]
    public void Add_FindsCycle_InDeepHierarchy_WithoutRecursion()
    {
        var root = new Group("root");
        var deepest = BuildChain(root, DeepHierarchyDepth);

        Assert.Throws<ArgumentException>("child", () => deepest.Add(root));

        Assert.Empty(deepest.Children);
    }

    /// <summary>
    /// Verifies that <c>Remove</c> removes a direct child, returns <see langword="true"/> and keeps the other
    /// children in order.
    /// </summary>
    [Fact]
    public void Remove_RemovesChild_AndReturnsTrue()
    {
        var group = new Group("root");
        var a = new Leaf("a");
        var b = new Leaf("b");
        var c = new Leaf("c");
        group.Add(a);
        group.Add(b);
        group.Add(c);

        var removed = group.Remove(b);

        Assert.True(removed);
        Assert.Equal([a, c], group.Children);
    }

    /// <summary>
    /// Verifies that <c>Remove</c> only considers direct children: a component that is unknown to the composite, or
    /// that is nested deeper, is left alone and <see langword="false"/> is returned.
    /// </summary>
    [Fact]
    public void Remove_ReturnsFalse_WhenComponentIsNotADirectChild()
    {
        var root = new Group("root");
        var folder = new Group("folder");
        var nested = new Leaf("nested");
        root.Add(folder);
        folder.Add(nested);

        Assert.False(root.Remove(nested));
        Assert.False(root.Remove(new Leaf("other")));

        Assert.Same(nested, Assert.Single(folder.Children));
        Assert.Same(folder, Assert.Single(root.Children));
    }

    /// <summary>
    /// Verifies that a null child is rejected by <c>Remove</c>.
    /// </summary>
    [Fact]
    public void Remove_ThrowsArgumentNullException_WhenChildIsNull()
    {
        var group = new Group("root");

        Assert.Throws<ArgumentNullException>("child", () => group.Remove(null!));
    }

    /// <summary>
    /// Verifies that only the first occurrence is removed if a component has been added more than once.
    /// </summary>
    [Fact]
    public void Remove_RemovesOnlyFirstOccurrence_WhenChildWasAddedTwice()
    {
        var group = new Group("root");
        var a = new Leaf("a");
        var b = new Leaf("b");
        group.Add(a);
        group.Add(b);
        group.Add(a);

        group.Remove(a);

        Assert.Equal([b, a], group.Children);
    }

    /// <summary>
    /// Verifies that <c>Remove</c> and <c>Contains</c> work by reference, so a different component that is equal
    /// according to its <c>Equals</c> is not mistaken for the one that was added.
    /// </summary>
    [Fact]
    public void RemoveAndContains_CompareByReference_NotByEquals()
    {
        var group = new Group("root");
        var first = new EqualGroup();
        var second = new EqualGroup();
        group.Add(first);
        group.Add(second);

        Assert.False(group.Contains(new EqualGroup()));
        Assert.True(group.Remove(second));

        Assert.Same(first, Assert.Single(group.Children));
        Assert.True(group.Contains(first));
        Assert.False(group.Contains(second));
    }

    /// <summary>
    /// Verifies that <c>Contains</c> finds direct children only.
    /// </summary>
    [Fact]
    public void Contains_ReturnsTrue_ForDirectChildrenOnly()
    {
        var root = new Group("root");
        var folder = new Group("folder");
        var nested = new Leaf("nested");
        root.Add(folder);
        folder.Add(nested);

        Assert.True(root.Contains(folder));
        Assert.False(root.Contains(nested));
        Assert.True(folder.Contains(nested));
        Assert.False(folder.Contains(root));
    }

    /// <summary>
    /// Verifies that a null child is rejected by <c>Contains</c>.
    /// </summary>
    [Fact]
    public void Contains_ThrowsArgumentNullException_WhenChildIsNull()
    {
        var group = new Group("root");

        Assert.Throws<ArgumentNullException>("child", () => group.Contains(null!));
    }

    /// <summary>
    /// Verifies that <c>Clear</c> removes all children of the composite, but leaves the children of its children
    /// alone.
    /// </summary>
    [Fact]
    public void Clear_RemovesAllChildren_ButNotTheirDescendants()
    {
        var root = new Group("root");
        var folder = new Group("folder");
        folder.Add(new Leaf("nested"));
        root.Add(new Leaf("a"));
        root.Add(folder);

        root.Clear();

        Assert.Empty(root.Children);
        Assert.Equal(new[] { "nested" }, NamesOf(folder.Children));
    }

    /// <summary>
    /// Verifies that <c>Clear</c> removes the children one at a time, from the last to the first, and calls
    /// <c>OnChildRemoved</c> for each of them while the composite is consistent.
    /// </summary>
    [Fact]
    public void Clear_CallsOnChildRemoved_ForEveryChild_FromLastToFirst()
    {
        var group = new RecordingGroup("root");
        group.Add(new Leaf("a"));
        group.Add(new Leaf("b"));
        group.Add(new Leaf("c"));
        group.Calls.Clear();

        group.Clear();

        Assert.Equal(new[] { "Removed c: [a,b]", "Removed b: [a]", "Removed a: []" }, group.Calls);
        Assert.Empty(group.Children);
    }

    /// <summary>
    /// Verifies that <c>Clear</c> does not call <c>OnChildRemoved</c> if there is nothing to remove.
    /// </summary>
    [Fact]
    public void Clear_DoesNotCallOnChildRemoved_WhenThereAreNoChildren()
    {
        var group = new RecordingGroup("root");

        group.Clear();

        Assert.Empty(group.Calls);
    }

    /// <summary>
    /// Verifies that <c>Clear</c> stops when <c>OnChildRemoved</c> throws: the exception is propagated, the child that
    /// was being removed stays removed and the children that have not been removed yet stay in the composite.
    /// </summary>
    [Fact]
    public void Clear_StopsAndKeepsRemainingChildren_WhenOnChildRemovedThrows()
    {
        var group = new RecordingGroup("root");
        group.Add(new Leaf("a"));
        group.Add(new Leaf("b"));
        group.Add(new Leaf("c"));
        var failure = new InvalidOperationException("failure");
        group.WhenRemoved = child =>
        {
            if (child.Name == "b")
            {
                throw failure;
            }
        };

        var thrown = Assert.Throws<InvalidOperationException>(() => group.Clear());

        Assert.Same(failure, thrown);
        Assert.Equal(new[] { "a" }, NamesOf(group.Children));
    }

    /// <summary>
    /// Verifies that the hooks run around the insertion, and that the child is not yet a child while
    /// <c>OnChildAdding</c> runs but already is when <c>OnChildAdded</c> runs, at the requested position.
    /// </summary>
    [Fact]
    public void Insert_CallsHooks_BeforeAndAfterInsertion()
    {
        var group = new RecordingGroup("root");
        group.Add(new Leaf("a"));
        group.Calls.Clear();

        group.Insert(0, new Leaf("b"));

        Assert.Equal(new[] { "Adding b: [a]", "Added b: [b,a]" }, group.Calls);
    }

    /// <summary>
    /// Verifies that a child rejected by <c>OnChildAdding</c> is not added: the exception is propagated, the composite
    /// is unchanged and <c>OnChildAdded</c> is not called.
    /// </summary>
    [Fact]
    public void Add_RejectsChild_WhenOnChildAddingThrows()
    {
        var group = new RecordingGroup("root");
        var rejection = new InvalidOperationException("rejected");
        group.WhenAdding = _ => throw rejection;

        var thrown = Assert.Throws<InvalidOperationException>(() => group.Add(new Leaf("a")));

        Assert.Same(rejection, thrown);
        Assert.Empty(group.Children);
        Assert.Equal(new[] { "Adding a: []" }, group.Calls);
    }

    /// <summary>
    /// Verifies that the child stays added if <c>OnChildAdded</c> throws: the exception is propagated, but there is no
    /// rollback.
    /// </summary>
    [Fact]
    public void Add_KeepsChild_WhenOnChildAddedThrows()
    {
        var group = new RecordingGroup("root");
        var failure = new InvalidOperationException("failure");
        group.WhenAdded = _ => throw failure;

        var thrown = Assert.Throws<InvalidOperationException>(() => group.Add(new Leaf("a")));

        Assert.Same(failure, thrown);
        Assert.Equal(new[] { "a" }, NamesOf(group.Children));
    }

    /// <summary>
    /// Verifies that <c>OnChildAdded</c> runs with a consistent composite that it can modify: here, a temporary child
    /// removes itself again right after it has been added.
    /// </summary>
    [Fact]
    public void OnChildAdded_CanModifyComposite_BecauseItIsConsistent()
    {
        var group = new RecordingGroup("root");
        group.WhenAdded = child =>
        {
            if (child.Name == "temp")
            {
                group.Remove(child);
            }
        };

        group.Add(new Leaf("a"));
        group.Add(new Leaf("temp"));

        Assert.Equal(new[] { "a" }, NamesOf(group.Children));
        Assert.Equal(
            new[] { "Adding a: []", "Added a: [a]", "Adding temp: [a]", "Added temp: [a,temp]", "Removed temp: [a]" },
            group.Calls);
    }

    /// <summary>
    /// Verifies that <c>OnChildRemoved</c> is called after a child has been removed, and only if a child has actually
    /// been removed.
    /// </summary>
    [Fact]
    public void Remove_CallsOnChildRemoved_OnlyWhenAChildWasRemoved()
    {
        var group = new RecordingGroup("root");
        var a = new Leaf("a");
        group.Add(a);
        group.Add(new Leaf("b"));
        group.Calls.Clear();

        Assert.False(group.Remove(new Leaf("other")));
        Assert.Empty(group.Calls);

        Assert.True(group.Remove(a));
        Assert.Equal(new[] { "Removed a: [b]" }, group.Calls);
    }

    /// <summary>
    /// Verifies that the child stays removed if <c>OnChildRemoved</c> throws, and that the exception is propagated.
    /// </summary>
    [Fact]
    public void Remove_KeepsChildRemoved_WhenOnChildRemovedThrows()
    {
        var group = new RecordingGroup("root");
        var a = new Leaf("a");
        group.Add(a);
        var failure = new InvalidOperationException("failure");
        group.WhenRemoved = _ => throw failure;

        var thrown = Assert.Throws<InvalidOperationException>(() => group.Remove(a));

        Assert.Same(failure, thrown);
        Assert.Empty(group.Children);
    }

    /// <summary>
    /// Verifies that the hooks are enough to keep a reference from each child to its parent and to allow every child
    /// only one parent, which the base class deliberately leaves to the derived classes.
    /// </summary>
    [Fact]
    public void Hooks_CanMaintainParentReferences_AndEnforceSingleParent()
    {
        var first = new SingleParentGroup("first");
        var second = new SingleParentGroup("second");
        var leaf = new OwnedLeaf("a");

        first.Add(leaf);

        Assert.Same(first, leaf.Parent);
        var exception = Assert.Throws<InvalidOperationException>(() => second.Add(leaf));
        Assert.Equal("a already belongs to first.", exception.Message);
        Assert.Empty(second.Children);
        Assert.Same(first, leaf.Parent);

        Assert.True(first.Remove(leaf));

        Assert.Null(leaf.Parent);

        second.Add(leaf);

        Assert.Same(second, leaf.Parent);

        second.Clear();

        Assert.Null(leaf.Parent);
    }

    /// <summary>
    /// Verifies that a composite can be used where a composite of a more general component type is expected, because
    /// the component type of <c>IComposite</c> is covariant.
    /// </summary>
    [Fact]
    public void Composite_CanBeUsedAsCompositeOfMoreGeneralComponent_BecauseComponentTypeIsCovariant()
    {
        var group = new Group("root");
        var leaf = new Leaf("a");
        group.Add(leaf);

        IComposite<object> composite = group;

        Assert.Same(leaf, Assert.Single(composite.Children));
    }

    /// <summary>
    /// Verifies that several threads can read a hierarchy at the same time as long as nobody modifies it.
    /// </summary>
    [Fact]
    public void Children_CanBeReadConcurrently_WhenHierarchyIsNotModified()
    {
        const int iterations = 200;
        var root = new Group("root");
        for (var branch = 0; branch < 4; branch++)
        {
            var group = new Group($"branch{branch}");
            for (var leaf = 0; leaf < 4; leaf++)
            {
                group.Add(new Leaf($"leaf{leaf}"));
            }

            root.Add(group);
        }

        RunConcurrently(_ =>
        {
            for (var i = 0; i < iterations; i++)
            {
                Assert.Equal(16, root.Weight);
                Assert.Equal(4, root.Children.Count);
                Assert.True(root.Contains(root.Children[2]));
            }
        });
    }

    // Built top-down, so that every added component is still empty and each check for cycles stays cheap.
    private static Group BuildChain(Group root, int depth)
    {
        var current = root;
        for (var level = 0; level < depth; level++)
        {
            var next = new Group("level");
            current.Add(next);
            current = next;
        }

        return current;
    }

    private static string[] NamesOf(IEnumerable<IItem> items)
    {
        return items.Select(item => item.Name).ToArray();
    }

    private static void RunConcurrently(Action<int> action)
    {
        var failures = new Exception?[ConcurrentThreadCount];
        using var startSignal = new Barrier(ConcurrentThreadCount);

        var threads = Enumerable.Range(0, ConcurrentThreadCount)
            .Select(index => new Thread(() =>
            {
                try
                {
                    startSignal.SignalAndWait();
                    action(index);
                }
                catch (Exception exception)
                {
                    failures[index] = exception;
                }
            }))
            .ToArray();

        foreach (var thread in threads)
        {
            thread.Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Assert.All(failures, failure => Assert.Null(failure));
    }

    private interface IItem
    {
        string Name { get; }

        int Weight { get; }
    }

    private sealed class Leaf : IItem
    {
        public Leaf(string name, int weight = 1)
        {
            Name = name;
            Weight = weight;
        }

        public string Name { get; }

        public int Weight { get; }
    }

    private class Group : Composite<IItem>, IItem
    {
        public Group(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public int Weight
        {
            get { return Children.Sum(child => child.Weight); }
        }
    }

    private sealed class RecordingGroup : Group
    {
        public RecordingGroup(string name) : base(name)
        {
        }

        public List<string> Calls { get; } = [];

        public Action<IItem>? WhenAdding { get; set; }

        public Action<IItem>? WhenAdded { get; set; }

        public Action<IItem>? WhenRemoved { get; set; }

        protected override void OnChildAdding(IItem child)
        {
            Record("Adding", child);
            WhenAdding?.Invoke(child);
        }

        protected override void OnChildAdded(IItem child)
        {
            Record("Added", child);
            WhenAdded?.Invoke(child);
        }

        protected override void OnChildRemoved(IItem child)
        {
            Record("Removed", child);
            WhenRemoved?.Invoke(child);
        }

        private void Record(string hook, IItem child)
        {
            Calls.Add($"{hook} {child.Name}: [{string.Join(",", NamesOf(Children))}]");
        }
    }

    private sealed class EqualGroup : Group
    {
        public EqualGroup() : base("equal")
        {
        }

        public override bool Equals(object? obj)
        {
            return true;
        }

        public override int GetHashCode()
        {
            return 0;
        }
    }

    private sealed class ObjectGroup : Composite<object>, IItem
    {
        public string Name
        {
            get { return "mixed"; }
        }

        public int Weight
        {
            get { return Children.Count; }
        }
    }

    private sealed class ForeignComposite : IComposite<IItem>, IItem
    {
        public ForeignComposite(string name)
        {
            Name = name;
        }

        public List<IItem> Members { get; } = [];

        public IReadOnlyList<IItem> Children
        {
            get { return Members; }
        }

        public string Name { get; }

        public int Weight
        {
            get { return Members.Sum(member => member.Weight); }
        }
    }

    private sealed class OwnedLeaf : IItem
    {
        public OwnedLeaf(string name)
        {
            Name = name;
        }

        public SingleParentGroup? Parent { get; set; }

        public string Name { get; }

        public int Weight
        {
            get { return 1; }
        }
    }

    private sealed class SingleParentGroup : Group
    {
        public SingleParentGroup(string name) : base(name)
        {
        }

        protected override void OnChildAdding(IItem child)
        {
            if (child is OwnedLeaf { Parent: { } parent } leaf)
            {
                throw new InvalidOperationException($"{leaf.Name} already belongs to {parent.Name}.");
            }
        }

        protected override void OnChildAdded(IItem child)
        {
            if (child is OwnedLeaf leaf)
            {
                leaf.Parent = this;
            }
        }

        protected override void OnChildRemoved(IItem child)
        {
            if (child is OwnedLeaf leaf)
            {
                leaf.Parent = null;
            }
        }
    }
}
