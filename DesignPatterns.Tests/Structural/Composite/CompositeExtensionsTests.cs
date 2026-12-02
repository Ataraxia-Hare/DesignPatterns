using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for the traversal operations in <see cref="CompositeExtensions"/>.
/// </summary>
/// <remarks>
/// Every test creates its own hierarchy. The fixtures cover composites derived from
/// <see cref="Composite{TComponent}"/> and a custom implementation of <see cref="IComposite{TComponent}"/>.
/// </remarks>
public class CompositeExtensionsTests
{
    private const int DeepHierarchyDepth = 100_000;

    /// <summary>
    /// Verifies that requesting descendants rejects a null composite immediately, before the lazy sequence is
    /// enumerated.
    /// </summary>
    [Fact]
    public void Descendants_ThrowsArgumentNullException_Eagerly()
    {
        IComposite<INode> composite = null!;

        Assert.Throws<ArgumentNullException>("composite", () => composite.Descendants());
        Assert.Throws<ArgumentNullException>("composite", () => composite.DescendantsWithDepth());
    }

    /// <summary>
    /// Verifies that an empty composite has no descendants.
    /// </summary>
    [Fact]
    public void Descendants_ReturnsEmptySequence_ForEmptyComposite()
    {
        var group = new Group("root");

        Assert.Empty(group.Descendants());
        Assert.Empty(group.DescendantsWithDepth());
    }

    /// <summary>
    /// Verifies that descendants are returned in depth-first pre-order and that the starting composite is excluded.
    /// </summary>
    [Fact]
    public void Descendants_ReturnsComponents_InDepthFirstPreOrder()
    {
        var root = new Group("root");
        var first = new Group("first");
        var second = new Group("second");
        root.Add(first);
        root.Add(new Leaf("middle"));
        root.Add(second);
        first.Add(new Leaf("first-child"));
        second.Add(new Leaf("second-child"));

        Assert.Equal(
            new[] { "first", "first-child", "middle", "second", "second-child" },
            root.Descendants().Select(component => component.Name));
    }

    /// <summary>
    /// Verifies that each descendant is paired with its depth, with the direct children at depth one.
    /// </summary>
    [Fact]
    public void DescendantsWithDepth_ReturnsDepth_ForEveryDescendant()
    {
        var root = new Group("root");
        var first = new Group("first");
        var second = new Group("second");
        root.Add(first);
        root.Add(new Leaf("middle"));
        root.Add(second);
        first.Add(new Leaf("first-child"));
        second.Add(new Leaf("second-child"));

        Assert.Equal(
            new[]
            {
                ("first", 1),
                ("first-child", 2),
                ("middle", 1),
                ("second", 1),
                ("second-child", 2)
            },
            root.DescendantsWithDepth().Select(item => (item.Component.Name, item.Depth)));
    }

    /// <summary>
    /// Verifies that a shared component is yielded once for each path that reaches it rather than globally deduplicated.
    /// </summary>
    [Fact]
    public void Descendants_YieldsSharedComponent_OncePerPath()
    {
        var root = new Group("root");
        var left = new Group("left");
        var right = new Group("right");
        var shared = new Group("shared");
        shared.Add(new Leaf("leaf"));
        left.Add(shared);
        right.Add(shared);
        root.Add(left);
        root.Add(right);

        Assert.Equal(
            new[] { "left", "shared", "leaf", "right", "shared", "leaf" },
            root.Descendants().Select(component => component.Name));
        Assert.Equal(
            new[] { 1, 2, 3, 1, 2, 3 },
            root.DescendantsWithDepth().Select(item => item.Depth));
    }

    /// <summary>
    /// Verifies that the sequence is lazy: changes made after requesting it but before enumerating it are reflected.
    /// </summary>
    [Fact]
    public void Descendants_IsLazy_UntilEnumerated()
    {
        var root = new Group("root");
        var descendants = root.Descendants();

        root.Add(new Leaf("added-later"));

        Assert.Equal(new[] { "added-later" }, descendants.Select(component => component.Name));
    }

    /// <summary>
    /// Verifies that the traversal works with custom implementations of <see cref="IComposite{TComponent}"/>.
    /// </summary>
    [Fact]
    public void Descendants_TraversesCustomComposite()
    {
        var root = new ManualComposite("root");
        var child = new ManualComposite("child");
        child.Members.Add(new Leaf("leaf"));
        root.Members.Add(child);

        Assert.Equal(new[] { "child", "leaf" }, root.Descendants().Select(component => component.Name));
    }

    /// <summary>
    /// Verifies that both traversal operations process a very deep hierarchy without overflowing the call stack.
    /// </summary>
    [Fact]
    public void Descendants_TraversesDeepHierarchy_WithoutRecursion()
    {
        var root = new Group("root");
        var current = root;
        for (var level = 0; level < DeepHierarchyDepth; level++)
        {
            var next = new Group($"level{level}");
            current.Add(next);
            current = next;
        }

        Assert.Equal(DeepHierarchyDepth, root.Descendants().Count());
        var deepest = Assert.Single(root.DescendantsWithDepth(), item => item.Depth == DeepHierarchyDepth);
        Assert.Equal($"level{DeepHierarchyDepth - 1}", deepest.Component.Name);
    }

    private interface INode
    {
        string Name { get; }
    }

    private sealed class Leaf : INode
    {
        public Leaf(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    private sealed class Group : Composite<INode>, INode
    {
        public Group(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    private sealed class ManualComposite : IComposite<INode>, INode
    {
        public ManualComposite(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public List<INode> Members { get; } = new();

        public IReadOnlyList<INode> Children => Members;
    }
}
