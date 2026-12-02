using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class TreeIteratorSample
{
    public static void Run()
    {
        var tree = new Tree(new TreeNode("Release",
            new TreeNode("Design", new TreeNode("API"), new TreeNode("Storage")),
            new TreeNode("Build"),
            new TreeNode("Test")));

        Console.WriteLine("-- Use the same iterator contract for a tree --");
        foreach (var node in tree)
        {
            Console.WriteLine($"Node: {node.Name}");
        }

        Console.WriteLine("-- Stop a traversal early and dispose its cursor --");
        using var iterator = tree.CreateIterator();
        while (iterator.MoveNext())
        {
            if (iterator.Current.Name == "Storage")
            {
                Console.WriteLine($"Found: {iterator.Current.Name}");
                break;
            }
        }
    }

    private sealed class TreeNode
    {
        public TreeNode(string name, params TreeNode[] children)
        {
            Name = name;
            Children = children;
        }

        public string Name { get; }
        public IReadOnlyList<TreeNode> Children { get; }
    }

    private sealed class Tree : Aggregate<TreeNode>
    {
        private readonly TreeNode _root;

        public Tree(TreeNode root)
        {
            _root = root;
        }

        public override IEnumerator<TreeNode> CreateIterator()
        {
            return new DepthFirstIterator(_root);
        }
    }

    private sealed class DepthFirstIterator : Iterator<TreeNode>
    {
        private readonly Stack<TreeNode> _pending = new();
        private readonly TreeNode _root;

        public DepthFirstIterator(TreeNode root)
        {
            _root = root;
            _pending.Push(root);
        }

        protected override bool MoveNextCore(out TreeNode current)
        {
            if (_pending.Count == 0)
            {
                current = null!;
                return false;
            }

            current = _pending.Pop();
            for (var index = current.Children.Count - 1; index >= 0; index--)
            {
                _pending.Push(current.Children[index]);
            }

            return true;
        }

        protected override void ResetCore()
        {
            _pending.Clear();
            _pending.Push(_root);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _pending.Clear();
            }

            base.Dispose(disposing);
        }
    }
}
