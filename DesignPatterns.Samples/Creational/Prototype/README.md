# Prototype Pattern

The Prototype pattern creates new objects by copying an existing instance, the prototype, instead of constructing them from scratch. It can be useful when constructing an object is expensive or needs a lot of configuration, when code should not depend on the concrete types it has to create, or when variations of an object differ only in their state, such as preconfigured shapes in a drawing tool or document templates. However, the result is only as good as the copy logic: a shallow copy shares every reference-type field with the original, so mutable state that is shared by accident leads to subtle bugs.

This sample includes two implementations:

- [`Prototype<T>`](../../../DesignPatterns/Creational/Prototype/Prototype.cs): a base class that implements [`IPrototype<T>`](../../../DesignPatterns/Creational/Prototype/IPrototype.cs). Its `Clone()` creates a shallow copy that a derived class can refine in a hook.
- [`PrototypeRegistry<TKey, TPrototype>`](../../../DesignPatterns/Creational/Prototype/PrototypeRegistry.cs): a thread-safe registry that returns a clone of the prototype registered under a key.

The implementations use these roles:

| Role | Member | Description |
| --- | --- | --- |
| Prototype | `IPrototype<T>` | Declares the strongly typed `Clone()` operation. Unlike `ICloneable`, it does not return `object`. A class that cannot derive from `Prototype<T>` can implement it directly, for example with a copy constructor. |
| Concrete prototype | A class derived from `Prototype<T>` | `T` is the class itself or the root class of a hierarchy, such as `abstract class Shape : Prototype<Shape>`. |
| Clone operation | `Clone()` | A public, non-virtual method that copies the fields without calling a constructor, calls `OnCloned(source)` on the copy and returns it. The copy has the runtime type of the original. |
| Hook | `OnCloned(source)` | A protected virtual method that runs on every copy. It does nothing by default; override it to deep copy reference-type fields or to reset state that must not be shared. |
| Prototype manager | `PrototypeRegistry<TKey, TPrototype>` | Stores prototypes by key and hands out clones of them. |

## Basic Prototype

In [`PrototypeSample.cs`](PrototypeSample.cs), `Document` inherits from `Prototype<Document>` and `DeepDocument` overrides the hook (abridged):

```csharp
private class Document : Prototype<Document>
{
    public Document(string title, params string[] tags)
    {
        ConstructorCalls++;
        Title = title;
        Tags = new List<string>(tags);
    }

    public string Title { get; set; }

    public List<string> Tags { get; protected set; }
}

private sealed class DeepDocument : Document
{
    protected override void OnCloned(Document source)
    {
        Tags = new List<string>(source.Tags);
    }
}
```

The client code is the same for both kinds of document: it clones the template, then changes the title of the copy and adds a tag to it:

```csharp
var copy = template.Clone();
copy.Title = "Quarterly report Q3";
copy.Tags.Add("q3");
```

`Clone()` copies the fields as they are. The title is a `string`, which is immutable, so changing it affects only the copy. With the default shallow copy, however, both documents refer to the same `Tags` list, so the tag added to the copy also appears in the template. `DeepDocument` gives the copy its own list in `OnCloned()`: when the hook runs, `this` is the copy and `source` is the instance that was cloned.

A copy is created without calling any constructor, which is what makes the pattern worthwhile when construction is expensive. The sample counts the constructor calls made during `Clone()` and prints `0`. Cloning through the `Document` type still produces the runtime type of the original, as the `Copy (DeepDocument)` line shows.

## Prototype Registry

[`PrototypeRegistrySample.cs`](PrototypeRegistrySample.cs) registers three preconfigured shapes in a `PrototypeRegistry<string, Shape>`. `Shape` inherits from `Prototype<Shape>`, so circles and squares can be registered side by side:

```csharp
var palette = new PrototypeRegistry<string, Shape>();
palette.Register("small-circle", new Circle("red", 5));
palette.Register("large-circle", new Circle("blue", 50));
palette.Register("square", new Square("green", 20));

var badge = palette.Create("small-circle");
badge.Color = "gold";
```

The caller only needs a key and the `Shape` base type; adding a variation means registering another configured instance, not writing another class. Every `Create(key)` call returns a new copy and the registry never exposes the registered instances, so customizing `badge` affects neither the prototype nor any other clone: the next clone of `small-circle` is still red.

For an unknown key, `Create(key)` throws a `KeyNotFoundException`, while `TryCreate(key, out clone)` returns `false` and sets `clone` to `null`. `Register(key, prototype)` replaces the prototype that is already registered under the key: clones made earlier keep their state and later clones come from the new prototype.

The last example uses a `Barrier` to start eight threads together so they clone the same prototype at the same time. All members of the registry are thread-safe and the cloning itself runs outside of any lock. Unlike the Singleton sample, where every thread observes the same instance, each thread receives its own clone, so the number of distinct clones is `8`.

## Behavior Notes

- `Clone()` is a shallow copy by default. Everything that is mutable and must not be shared with the original, such as collections, nested objects, or buffers, has to be copied in `OnCloned()`. Fields assigned there cannot be `readonly`; if that is a problem, implement `IPrototype<T>` directly, for example with a copy constructor. The registry accepts any `IPrototype<T>`.
- A copy is created without running a constructor, so initialization that every instance needs, such as generating a unique identifier or registering the instance somewhere, must be repeated in `OnCloned()`.
- If `OnCloned()` throws, the exception propagates out of `Clone()` and the partially initialized copy is discarded. The registry does not catch exceptions thrown while cloning either.
- The registry stores the instance passed to `Register(...)` without copying it. Do not modify that instance afterwards; otherwise, every later clone reflects the change.
- `Clone()` only reads the original and performs no locking, so an instance can be cloned from several threads at the same time as long as it is not modified concurrently and its `OnCloned()` is thread-safe.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Prototype examples print:

```text
-- Shallow copy (default behavior) --
Template: Quarterly report [finance, q3]
Copy (Document): Quarterly report Q3 [finance, q3]
Tags list shared with the template: True
Constructor calls during Clone(): 0
-- Deep copy (OnCloned override) --
Template: Quarterly report [finance]
Copy (DeepDocument): Quarterly report Q3 [finance, q3]
Tags list shared with the template: False
Constructor calls during Clone(): 0
-- Create from registered prototypes --
Registered prototypes: 3
small-circle: red circle with radius 5
large-circle: blue circle with radius 50
square: green square with side 20
-- Customize a clone --
Customized clone: gold circle with radius 5
Next clone of small-circle: red circle with radius 5
-- Unknown key --
TryCreate: no prototype is registered for hexagon.
Create threw KeyNotFoundException: No prototype is registered for the key 'hexagon'.
-- Replace a prototype --
Clone made before the replacement: red circle with radius 5
Clone made after the replacement: black circle with radius 3
-- Concurrent creation --
Threads cloning concurrently: 8
Distinct clones observed: 8
```

The shallow copy shares its tag list with the template while the deep copy does not, and neither copy calls a constructor. The registry creates independent clones by key, and every thread receives its own clone.
