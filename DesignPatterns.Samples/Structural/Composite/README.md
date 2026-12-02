# Composite Pattern

The Composite pattern composes objects into part-whole hierarchies and lets clients use an individual object and a group of objects through the same component type. A composite implements the operations of that type in terms of its children, while a leaf performs the operation itself. This is useful for file systems, organization charts, menus, and other nested structures. However, the shared component type can obscure whether an object is a leaf or a group, and constraints such as single-parent ownership must be implemented by the application.

The examples use the following library types:

- [`IComposite<TComponent>`](../../../DesignPatterns/Structural/Composite/IComposite.cs): identifies a component that exposes children, so traversal can distinguish composites from leaves.
- [`Composite<TComponent>`](../../../DesignPatterns/Structural/Composite/Composite.cs): manages ordered children and prevents cycles, with hooks for application-specific behavior.
- [`CompositeExtensions`](../../../DesignPatterns/Structural/Composite/CompositeExtensions.cs): provides iterative depth-first traversal and optional depth information.

The implementations use these roles:

| Role | Member | Description |
| --- | --- | --- |
| Component | `IFileSystemItem`, `IEmployee` | The common type that declares operations shared by leaves and composites. |
| Leaf | `FileItem` | Answers size queries directly and does not expose child management. |
| Composite | `Folder`, `Employee` | Implements the component type and composes children of that same component type. |
| Child management | `Add`, `Insert`, `Remove`, `Clear` | Adds, orders and removes direct children of a composite. Leaves do not implement these operations. |
| Composite marker | `IComposite<TComponent>.Children` | Exposes a composite's ordered children as a read-only view. |
| Traversal | `Descendants`, `DescendantsWithDepth` | Visits descendants in depth-first pre-order without recursion; the composite itself is excluded. |
| Change hooks | `OnChildAdding`, `OnChildAdded`, `OnChildRemoved` | Let a derived composite validate a child and react to completed additions and removals. |

## File System

In [`CompositeSample.cs`](CompositeSample.cs), `FileItem` is a leaf and `Folder` is a composite. Both implement `IFileSystemItem`, which lets the client print any node or ask it for its size without branching on its concrete type (abridged):

```csharp
private interface IFileSystemItem
{
    string Name { get; }

    int Size { get; }

    void Print(string indent);
}

private sealed class Folder : Composite<IFileSystemItem>, IFileSystemItem
{
    public int Size => Children.Sum(child => child.Size);

    public void Print(string indent)
    {
        Console.WriteLine($"{indent}{Name}/ ({Size} KB)");
        foreach (var child in Children)
        {
            child.Print(indent + "  ");
        }
    }
}
```

The sample builds a workspace containing folders and files, then prints the hierarchy and its aggregate size. It also tries to add the root beneath one of its descendants. `Composite<TComponent>` rejects that operation because it would create a cycle, leaving the hierarchy and its size unchanged.

## Parent References and Cached Values

In [`CompositeHooksSample.cs`](CompositeHooksSample.cs), each file and folder holds a reference to its parent. `OnChildAdding` enforces single-parent ownership; `OnChildAdded` and `OnChildRemoved` update parent references and invalidate cached folder sizes:

```csharp
protected override void OnChildAdding(IFileSystemItem child)
{
    if (child.Parent != null)
    {
        throw new InvalidOperationException($"{child.Name} already belongs to {child.Parent.Name}.");
    }
}

protected override void OnChildAdded(IFileSystemItem child)
{
    child.Parent = this;
    InvalidateSize();
}

protected override void OnChildRemoved(IFileSystemItem child)
{
    child.Parent = null;
    InvalidateSize();
}
```

When a file's size changes, it invalidates its parent's cache. Each folder clears its own cached size and continues invalidating up the parent chain. The sample reads a cached total, changes the file size, and reads the recomputed total; it also demonstrates rejecting a second parent and moving the file after removing it from its original folder.

## Depth-First Traversal

In [`CompositeTraversalSample.cs`](CompositeTraversalSample.cs), every `Employee` can have reports. An employee with no reports is an empty composite, unlike the `FileItem` leaf in the file-system example. `DescendantsWithDepth` visits every report in depth-first pre-order and returns its depth, while `Descendants` returns only the components:

```csharp
foreach (var (employee, depth) in ceo.DescendantsWithDepth())
{
    Console.WriteLine($"{new string(' ', depth * 2)}{employee.Name} - {employee.Title} (depth {depth})");
}

Console.WriteLine($"People below {ceo.Name}: {ceo.Descendants().Count()}");
```

Both operations are lazy and iterative, so they do not consume the call stack on a deep hierarchy. A component shared by multiple composites appears once for each path that reaches it.

## Behavior Notes

- `Children` is an ordered, live, read-only view. Changes must go through the composite's child-management methods.
- `Add` and `Insert` reject `null`, a path back to the receiving composite, or a child whose subtree already contains a cycle. The check runs before insertion hooks, including for children that use a different component type. Sharing an acyclic subtree or adding the same child twice is allowed.
- `Contains` and `Remove` compare by reference and consider direct children only. `Remove` removes the first matching occurrence.
- `OnChildAdding` runs before insertion and can reject a child; if it throws, the composite is unchanged. `OnChildAdded` runs after insertion; if it throws, the child remains added. `OnChildRemoved` runs after removal, and a throwing hook does not restore the child.
- `Clear` removes children one at a time from last to first and calls `OnChildRemoved` after each removal. If a hook throws, children not yet removed remain.
- The base class is not thread-safe for mutation. Concurrent reads are safe only while the hierarchy is not being modified.
- Traversal requires an acyclic hierarchy. Results are unspecified if the hierarchy changes during enumeration.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Composite examples print:

```text
-- File system hierarchy --
workspace/ (40 KB)
  documents/ (20 KB)
    guide.txt (12 KB)
    notes.txt (8 KB)
  source/ (20 KB)
    Program.cs (15 KB)
    README.md (5 KB)
Total size: 40 KB
Cycle rejected: Adding the component would make the hierarchy cyclic. (Parameter 'child')
Size after rejected change: 40 KB
-- Parent references and cached sizes --
Initial size: 10 KB (cached: True)
After file update: 14 KB (cached: True)
Full path: root/reports/summary.csv
Second parent rejected: summary.csv already belongs to reports.
After moving the file: other/summary.csv
-- Organization chart --
  Morgan - Engineering (depth 1)
    Casey - Developer (depth 2)
    Jordan - Developer (depth 2)
  Taylor - Sales (depth 1)
    Riley - Account Executive (depth 2)
People below Avery: 5
```

The file-system sample demonstrates the uniform component interface and cycle prevention. The hooks sample applies application-specific parent ownership and cache invalidation without adding those policies to the base class. The organization chart demonstrates ordered depth-first traversal and the depth reported for each descendant.

To run just the [Composite unit tests](../../../DesignPatterns.Tests/Structural/Composite/):

```sh
dotnet test DesignPatterns.Tests --filter "FullyQualifiedName~Structural.Composite"
```
