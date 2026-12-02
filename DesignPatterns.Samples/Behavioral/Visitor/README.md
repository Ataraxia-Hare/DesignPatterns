# Visitor Pattern

The Visitor pattern separates operations from the elements they act on. Each concrete element accepts a visitor and selects its own typed `Visit` overload; the concrete visitor supplies the operation. This double dispatch lets a stable element structure gain new operations without adding those operations to the elements.

This implementation includes:

- [`IVisitor<TElement>`](../../../DesignPatterns/Behavioral/Visitor/IVisitor.cs): a contravariant operation contract for one reference-type element.
- [`IVisitable<TVisitor>`](../../../DesignPatterns/Behavioral/Visitor/IVisitable.cs): a contravariant acceptance contract shared by different elements.
- [`Visitable<TVisitor>`](../../../DesignPatterns/Behavioral/Visitor/Visitable.cs): an optional element base class that rejects a null visitor before calling the concrete dispatch hook.

| Role | Sample member | Description |
| --- | --- | --- |
| Client / object structure | `Run()`, `shapes` | Traverses different elements through `IVisitable<IShapeVisitor>`. |
| Domain visitor contract | `IShapeVisitor` | Combines `IVisitor<Circle>` and `IVisitor<Rectangle>`. |
| Concrete elements | `Circle`, `Rectangle` | Store shape data and dispatch with `visitor.Visit(this)`. |
| Concrete visitors | `DescriptionVisitor`, `AreaVisitor` | Describe the shapes or accumulate their total area. |

## Two Operations on the Same Shapes

[`VisitorSample.cs`](VisitorSample.cs) defines the supported element types in one domain interface:

```csharp
private interface IShapeVisitor : IVisitor<Circle>, IVisitor<Rectangle>
{
}
```

Each sealed element derives from `Visitable<IShapeVisitor>` and implements its own dispatch hook:

```csharp
protected override void OnAccept(IShapeVisitor visitor) => visitor.Visit(this);
```

The `Visit(this)` call belongs in each concrete element, not in a shared element base: the compile-time type of `this` selects the overload. The caller only needs the acceptance contract:

```csharp
IVisitable<IShapeVisitor>[] shapes = { new Circle(2), new Rectangle(3, 4) };
var description = new DescriptionVisitor();
var area = new AreaVisitor();

foreach (var shape in shapes)
{
    shape.Accept(description);
    shape.Accept(area);
}
```

The description visitor stores one line per shape, while the area visitor accumulates a numeric result. Neither operation modifies the shapes or uses casts, `dynamic`, reflection or type switches. Another operation can implement `IShapeVisitor` without changing either element.

## Behavior Notes

- `Visitable<TVisitor>.Accept(null)` throws `ArgumentNullException` with parameter name `visitor` before calling `OnAccept`. Otherwise it calls the hook exactly once with the original visitor.
- Concrete hooks select their typed visitor operation. Implementations of `IVisitor<TElement>.Visit` are responsible for rejecting null elements; the sample visitors do so. Elements may implement `IVisitable<TVisitor>` directly when they cannot inherit the optional base class.
- All type parameters are reference types. Contravariance allows a visitor for a broader element type to satisfy a narrower operation contract, and an element accepting a domain visitor interface to satisfy an acceptance contract for a concrete visitor.
- Acceptance is synchronous. Exceptions from dispatch or visitor operations propagate unchanged, and partial effects are not rolled back.
- The base class has no mutable state and does not retain, copy, own or dispose visitors. Repeated and nested visits are not restricted. Concrete elements and visitors determine thread safety and reentrancy.
- Results belong to each visitor. `AreaVisitor` accumulates across visits, so use a new instance for a fresh total. Different visitor instances have independent state.
- The library does not store or traverse elements automatically. This sample's client chooses collection order; tree traversal and recursion can instead belong to the client, element or visitor.
- Visitor works best with a stable set of element types. Adding a new type requires extending the domain visitor interface and updating every concrete visitor; there is no silent fallback for unsupported types.

## Run the Sample

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Visitor example prints:

```text
-- Describe different shapes through one element contract --
Circle (radius: 2)
Rectangle (width: 3, height: 4)
-- Add an area operation without changing the shapes --
Total area: 24.57
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/Visitor/) cover null guards, hook and element identity, concrete overload selection through shared contracts, independent operations and visitor state, repeated acceptance, synchronous execution, exception propagation and retry, generic variance, and direct interface implementation.
