# DesignPatterns

A C# collection of all 23 Gang of Four (GoF) design patterns, with reusable implementations, runnable examples, and unit
tests. Explore how each pattern works, when to use it, and the trade-offs involved.

The library provides generic contracts, base classes, and helpers rather than application-specific business logic. Each
pattern's sample README explains its roles, usage, and implementation details.

[Quick start](#quick-start) | [Pattern catalog](#pattern-catalog) | [Usage example](#usage-example) | [Project structure](#project-structure) | [Development](#development) | [Contributing](#contributing) | [License](#license)

## Quick Start

### Requirements

Install the [.NET 9 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/9.0), which is also used by CI, and Git to
clone the repository.

| Project                     | Target framework           | Purpose                                                                                   |
|-----------------------------|----------------------------|-------------------------------------------------------------------------------------------|
| `DesignPatterns`            | `netstandard2.0`, `net8.0` | Uses Microsoft's `System.Memory` compatibility package only on `netstandard2.0`.           |
| `DesignPatterns.Samples`    | `net9.0`                   | Console examples for every pattern.                                                       |
| `DesignPatterns.Tests`      | `net9.0`                   | xUnit tests for the library.                                                              |
| `DesignPatterns.Benchmarks` | `net9.0`                   | BenchmarkDotNet comparisons of collection creation and reuse. |

The library's target frameworks determine application compatibility; building and running the entire solution requires
the SDK above.

### Build and Run

```sh
git clone https://github.com/Ataraxia-Hare/DesignPatterns.git
cd DesignPatterns
dotnet restore DesignPatterns.sln
dotnet build DesignPatterns.sln --configuration Release --no-restore
dotnet run --project DesignPatterns.Samples --configuration Release --no-build
dotnet test DesignPatterns.sln --configuration Release --no-build
```

Run subsequent commands from the repository root. The sample program runs **all examples in sequence**; it does not
select a pattern through command-line arguments. See [`Program.cs`](DesignPatterns.Samples/Program.cs) for the execution
order.

New to design patterns? Start with [Strategy](DesignPatterns.Samples/Behavioral/Strategy/README.md) for interchangeable
algorithms, [Composite](DesignPatterns.Samples/Structural/Composite/README.md) for files and folders,
or [Singleton](DesignPatterns.Samples/Creational/Singleton/README.md) for shared instances and initialization.

## Pattern Catalog

Each entry links to its sample guide, library implementation, and unit tests.

### Creational Patterns

Control how objects are created.

| Pattern          | Purpose                                                                        | Resources                                                                                                                                                                               |
|------------------|--------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Abstract Factory | Create families of related objects without coupling clients to concrete types. | [Guide](DesignPatterns.Samples/Creational/AbstractFactory/README.md) / [Source](DesignPatterns/Creational/AbstractFactory/) / [Tests](DesignPatterns.Tests/Creational/AbstractFactory/) |
| Builder          | Separate step-by-step construction from the resulting representation.          | [Guide](DesignPatterns.Samples/Creational/Builder/README.md) / [Source](DesignPatterns/Creational/Builder/) / [Tests](DesignPatterns.Tests/Creational/Builder/)                         |
| Factory Method   | Let derived creators determine which concrete product to create.               | [Guide](DesignPatterns.Samples/Creational/FactoryMethod/README.md) / [Source](DesignPatterns/Creational/FactoryMethod/) / [Tests](DesignPatterns.Tests/Creational/FactoryMethod/)       |
| Prototype        | Create objects by cloning existing instances.                                  | [Guide](DesignPatterns.Samples/Creational/Prototype/README.md) / [Source](DesignPatterns/Creational/Prototype/) / [Tests](DesignPatterns.Tests/Creational/Prototype/)                   |
| Singleton        | Provide one shared instance per concrete singleton type.                       | [Guide](DesignPatterns.Samples/Creational/Singleton/README.md) / [Source](DesignPatterns/Creational/Singleton/) / [Tests](DesignPatterns.Tests/Creational/Singleton/)                   |

### Structural Patterns

Compose objects and types into larger structures.

| Pattern   | Purpose                                                       | Resources                                                                                                                                                             |
|-----------|---------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Adapter   | Make an existing object usable through a different interface. | [Guide](DesignPatterns.Samples/Structural/Adapter/README.md) / [Source](DesignPatterns/Structural/Adapter/) / [Tests](DesignPatterns.Tests/Structural/Adapter/)       |
| Bridge    | Vary an abstraction independently from its implementation.    | [Guide](DesignPatterns.Samples/Structural/Bridge/README.md) / [Source](DesignPatterns/Structural/Bridge/) / [Tests](DesignPatterns.Tests/Structural/Bridge/)          |
| Composite | Treat individual objects and groups uniformly in a hierarchy. | [Guide](DesignPatterns.Samples/Structural/Composite/README.md) / [Source](DesignPatterns/Structural/Composite/) / [Tests](DesignPatterns.Tests/Structural/Composite/) |
| Decorator | Add behavior by wrapping objects that share a contract.       | [Guide](DesignPatterns.Samples/Structural/Decorator/README.md) / [Source](DesignPatterns/Structural/Decorator/) / [Tests](DesignPatterns.Tests/Structural/Decorator/) |
| Facade    | Expose a simplified entry point to a subsystem.               | [Guide](DesignPatterns.Samples/Structural/Facade/README.md) / [Source](DesignPatterns/Structural/Facade/) / [Tests](DesignPatterns.Tests/Structural/Facade/)          |
| Flyweight | Share reusable objects to reduce duplicate state.             | [Guide](DesignPatterns.Samples/Structural/Flyweight/README.md) / [Source](DesignPatterns/Structural/Flyweight/) / [Tests](DesignPatterns.Tests/Structural/Flyweight/) |
| Proxy     | Control access to an object through a stand-in.               | [Guide](DesignPatterns.Samples/Structural/Proxy/README.md) / [Source](DesignPatterns/Structural/Proxy/) / [Tests](DesignPatterns.Tests/Structural/Proxy/)             |

### Behavioral Patterns

Organize algorithms, responsibilities, and collaboration between objects.

| Pattern                 | Purpose                                                                  | Resources                                                                                                                                                                                                 |
|-------------------------|--------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Chain of Responsibility | Pass requests along handlers, illustrated by expense approval.           | [Guide](DesignPatterns.Samples/Behavioral/ChainOfResponsibility/README.md) / [Source](DesignPatterns/Behavioral/ChainOfResponsibility/) / [Tests](DesignPatterns.Tests/Behavioral/ChainOfResponsibility/) |
| Command                 | Encapsulate requests for queuing, execution, and optional undo.          | [Guide](DesignPatterns.Samples/Behavioral/Command/README.md) / [Source](DesignPatterns/Behavioral/Command/) / [Tests](DesignPatterns.Tests/Behavioral/Command/)                                           |
| Interpreter             | Evaluate expression trees for arithmetic and short-circuit rules.        | [Guide](DesignPatterns.Samples/Behavioral/Interpreter/README.md) / [Source](DesignPatterns/Behavioral/Interpreter/) / [Tests](DesignPatterns.Tests/Behavioral/Interpreter/)                               |
| Iterator                | Traverse collections independently of their representation.              | [Guide](DesignPatterns.Samples/Behavioral/Iterator/README.md) / [Source](DesignPatterns/Behavioral/Iterator/) / [Tests](DesignPatterns.Tests/Behavioral/Iterator/)                                        |
| Mediator                | Coordinate peers without direct dependencies between them.               | [Guide](DesignPatterns.Samples/Behavioral/Mediator/README.md) / [Source](DesignPatterns/Behavioral/Mediator/) / [Tests](DesignPatterns.Tests/Behavioral/Mediator/)                                        |
| Memento                 | Capture and restore state through opaque snapshots.                      | [Guide](DesignPatterns.Samples/Behavioral/Memento/README.md) / [Source](DesignPatterns/Behavioral/Memento/) / [Tests](DesignPatterns.Tests/Behavioral/Memento/)                                           |
| Observer                | Notify subscribers of changes, illustrated by weather updates.           | [Guide](DesignPatterns.Samples/Behavioral/Observer/README.md) / [Source](DesignPatterns/Behavioral/Observer/) / [Tests](DesignPatterns.Tests/Behavioral/Observer/)                                        |
| State                   | Change behavior with the current state and its transitions.              | [Guide](DesignPatterns.Samples/Behavioral/State/README.md) / [Source](DesignPatterns/Behavioral/State/) / [Tests](DesignPatterns.Tests/Behavioral/State/)                                                 |
| Strategy                | Select interchangeable algorithms, such as shipping quotes or discounts. | [Guide](DesignPatterns.Samples/Behavioral/Strategy/README.md) / [Source](DesignPatterns/Behavioral/Strategy/) / [Tests](DesignPatterns.Tests/Behavioral/Strategy/)                                        |
| Template Method         | Define a fixed workflow with customizable steps.                         | [Guide](DesignPatterns.Samples/Behavioral/TemplateMethod/README.md) / [Source](DesignPatterns/Behavioral/TemplateMethod/) / [Tests](DesignPatterns.Tests/Behavioral/TemplateMethod/)                      |
| Visitor                 | Add operations to a stable element structure, such as shapes.            | [Guide](DesignPatterns.Samples/Behavioral/Visitor/README.md) / [Source](DesignPatterns/Behavioral/Visitor/) / [Tests](DesignPatterns.Tests/Behavioral/Visitor/)                                           |

### Pool (outside the GoF catalog)

[Object Pool guide](DesignPatterns.Samples/Pool/ObjectPool/README.md) / [Source](DesignPatterns/Pool/ObjectPool/) / [Tests](DesignPatterns.Tests/Pool/ObjectPool/) — reuse objects with a thread-safe, bounded idle cache.

## Usage Example

All 23 GoF patterns use `using DP;`. Creational, Structural, and Behavioral are source folders, not namespaces.
When migrating, replace the old category imports and add only the utility imports you need:

| Import | Components |
|--------|------------|
| `using DP.Pool;` | Object pools, collection pools, and pooled arrays |
| `using DP.Collections;` | Collection utilities such as `LazySortList<T>` |
| `using DP.Containers;` | Handle management with `DefaultHandle<THandle, TDefault>` |

Reference [`DesignPatterns.csproj`](DesignPatterns/DesignPatterns.csproj) from your application. For example, from your
application directory, adjust the path to your checkout:

```powershell
dotnet add reference "..\DesignPatterns\DesignPatterns\DesignPatterns.csproj"
```

The Strategy pattern lets a client replace an algorithm without recreating its context:

```csharp
using System;
using DP;

var pricing = new StrategyContext<decimal, decimal>(
    new DelegateStrategy<decimal, decimal>(subtotal => subtotal));

Console.WriteLine(pricing.Execute(100m)); // 100

pricing.Strategy = new DelegateStrategy<decimal, decimal>(
    subtotal => subtotal * 0.9m);

Console.WriteLine(pricing.Execute(100m)); // 90
```

See the [Strategy guide](DesignPatterns.Samples/Behavioral/Strategy/README.md) for class-based algorithms, delegate
captures, and behavior guarantees.

Patterns are tools, not requirements: use them when they clarify a real design problem. Thread safety, object ownership,
and exception behavior vary by implementation; consult the relevant guide and API documentation rather than assuming a
shared policy.

## Collections

[`LazySortList<T>`](DesignPatterns/Collections/LazySortList.cs) batches writes when you need ordered reads but
do not need to maintain order after every append. See the [tests](DesignPatterns.Tests/Collections/LazySortListTests.cs).

```csharp
using System.Collections.Generic;
using DP.Collections;

var numbers = new LazySortList<int> { 3, 1 };
numbers.AddRange(new[] { 4, 2 }); // No comparisons yet. IsSorted is false.
var first = numbers[0];           // Sorts once and returns 1.
numbers.EnsureSorted();           // No additional comparisons.

numbers.Sort(Comparer<int>.Create((x, y) => y.CompareTo(x)));
numbers.Add(5);                   // Retains descending order for the next read.
foreach (var number in numbers)   // Sorts before enumeration: 5, 4, 3, 2, 1.
    System.Console.WriteLine(number);

var byLength = Comparer<string>.Create((x, y) => x.Length.CompareTo(y.Length));
var words = new LazySortList<string>(byLength) { "pear", "fig", "banana" };
var shortest = words[0];          // "fig"
```

The list implements both `IReadOnlyList<T>` and `ICollection<T>`. `CopyTo` copies in enumeration order.
All indices are sorted positions. Indexer reads **and writes**, `IndexOf`, `RemoveAt`, `GetEnumerator`, `CopyTo`, `Sort()`
and `EnsureSorted()` sort only when needed. A replacement or nonempty append marks the order unknown unless
at most one item remains. `Sort(comparer)` changes the retained ordering and applies it immediately; `null`
restores the default. Keep sort keys and comparer behavior fixed while items are stored.

`Count`, `Capacity`, `IsSorted`, `Contains`, `Remove` and `Clear` never sort. Removal preserves known order;
`Clear` resets it to sorted. Searches and removal by value use default equality, not ordering equivalence.
The in-place sort retains duplicates but is not stable. Failed sorts leave the order unknown without rollback.
The collection is not thread-safe, even for concurrent reads.

### Pooled arrays

[`PooledArray<T>`](DesignPatterns/Pool/Buffers/PooledArray.cs) owns a contiguous rental until resized or disposed.
Use `Clear()` to reuse capacity and `TrimExcess()` to release excess storage. Pooling can reduce allocations but
does not eliminate them. Do not share an instance across threads or keep spans or element references across mutations.

```csharp
using DP.Pool;

using var values = new PooledArray<int>(capacity: 32, clearArray: true);
values.Add(42);
values.Span[0]++;
Console.WriteLine(values.Pop()); // 43
```

### Collection pools

[`CollectionsPool`](DesignPatterns/Pool/Collections/CollectionsPool.cs) rents empty lists, sets, dictionaries,
queues, stacks and linked lists. Each closed type has an independent, synchronized pool. The collection itself
belongs to one caller; return it exactly once and never use it afterwards. A duplicate still cached is ignored,
but a stale reference cannot be distinguished from a fresh rental.

```csharp
using DP.Pool;

// Optional startup configuration; changing it drops cached entries and resets this pool's counters.
ListPool<int>.Configure(new CollectionPoolOptions(maxRetainedPerBucket: 4,
    maxRetainedCapacity: 4096, maxRetainedTotal: 32));
var values = CollectionsPool.RentList<int>(128);
try
{
    values.Add(42);
}
finally
{
    CollectionsPool.Return(values);
}
var snapshot = ListPool<int>.Statistics;
```

The limits shown are the defaults. A size hint selects the first available matching or larger bucket,
not a guaranteed minimum capacity. Sizes round up to powers of two (0 shares 1). Lists use capacity;
other types use the count before clearing. Linked lists reuse only the list, not its nodes. Returns clear
even rejected collections. Custom comparers and derived types are not cached.

On .NET 8 the limit also checks actual buffer capacity. On .NET Standard 2.0 sets, dictionaries, queues
and stacks have no public capacity query, so the limit applies to count and these pools use weak references.
GC may reclaim even small entries. Statistics are consistent snapshots per pool; discarded entries include
rejected returns and observed expired references.

Run the [benchmarks](DesignPatterns.Benchmarks/CollectionsPoolBenchmarks.cs) with
`dotnet run --project DesignPatterns.Benchmarks -c Release -- --filter "*CollectionsPool*" --job short --iterationTime 150`.
Each operation writes 128 integers, including return and cleanup for pooled collections.

## Project Structure

```text
DesignPatterns.sln
DesignPatterns\              Reusable library
    Creational\             5 creational patterns
    Structural\             7 structural patterns
    Behavioral\             11 behavioral patterns
    Pool\                   Object pools, pooled arrays and bucket-based collection pools
    Collections\            Reusable collection utilities
    Polyfills\              Compatibility attributes for older targets
DesignPatterns.Samples\      Console examples and per-pattern README files
DesignPatterns.Tests\        xUnit tests organized by category and pattern
DesignPatterns.Benchmarks\   BenchmarkDotNet benchmarks
.github\workflows\           Quality checks, PR title checks, and releases
```

## Development

The [quality workflow](.github/workflows/dotnet-quality.yml) restores dependencies, verifies formatting, builds with
warnings treated as errors, and runs tests. To perform the same checks locally:

```sh
dotnet restore DesignPatterns.sln
dotnet format DesignPatterns.sln --no-restore --verify-no-changes
dotnet build DesignPatterns.sln --configuration Release --no-restore -warnaserror
dotnet test DesignPatterns.sln --configuration Release --no-build
```

To run one pattern's tests during development, use a namespace filter:

```sh
dotnet test DesignPatterns.Tests --filter "FullyQualifiedName~Structural.Composite"
```

The library uses C# 8.0, nullable reference types, and generated XML API documentation. Keep changes compatible with
both library targets.

## Contributing

Bug reports, documentation improvements, examples, and focused code changes are welcome.
Read [CONTRIBUTING.md](CONTRIBUTING.md) for the workflow, English Conventional Commit format, and pull request
guidelines. Discuss significant changes in an issue before implementation.

## License

Distributed under the [MIT License](LICENSE).
