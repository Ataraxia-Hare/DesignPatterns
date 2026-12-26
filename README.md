# DesignPatterns

This C# library covers all 23 Gang of Four (GoF) design patterns and additional
[non-GoF patterns and utilities](#non-gof-patterns-and-utilities) for pooling, collections, and handles.
The catalog links to usage guides, implementations, and unit tests.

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

Each entry links to its guide, library implementation, and unit tests.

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

### Non-GoF Patterns and Utilities

| Pattern          | Purpose                                                      | Resources |
|------------------|--------------------------------------------------------------|-----------|
| Object Pool      | Reuse objects with a thread-safe, bounded idle cache.         | [Guide](DesignPatterns.Samples/Pool/ObjectPool/README.md) / [Source](DesignPatterns/Pool/ObjectPool/) / [Tests](DesignPatterns.Tests/Pool/ObjectPool/) |
| Pooled Array     | Rent a contiguous buffer that grows as you add elements.     | [Guide](DesignPatterns.Samples/Pool/Buffers/README.md) / [Source](DesignPatterns/Pool/Buffers/PooledArray.cs) / [Tests](DesignPatterns.Tests/Pool/Buffers/PooledArrayTests.cs) |
| Collection Pools | Rent and return reusable collections by type and size.       | [Guide](DesignPatterns.Samples/Pool/Collections/README.md) / [Source](DesignPatterns/Pool/Collections/) / [Tests](DesignPatterns.Tests/Pool/Collections/CollectionsPoolTests.cs) |
| LazySortList     | Defer sorting until an operation needs ordered elements.     | [Guide](DesignPatterns.Samples/Collections/LazySortList/README.md) / [Source](DesignPatterns/Collections/LazySortList.cs) / [Tests](DesignPatterns.Tests/Collections/LazySortListTests.cs) |
| DefaultHandle    | Replace a handle and restore its original default instance.  | [Guide](DesignPatterns.Samples/Containers/DefaultHandle/README.md) / [Source](DesignPatterns/Containers/DefaultHandle.cs) / [Tests](DesignPatterns.Tests/Containers/DefaultHandleTests.cs) |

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

## Project Structure

```text
DesignPatterns.sln
DesignPatterns\              Reusable library
    Creational\             5 creational patterns
    Structural\             7 structural patterns
    Behavioral\             11 behavioral patterns
    Pool\                   Object pools, pooled arrays and bucket-based collection pools
    Collections\            Reusable collection utilities
    Containers\             Replaceable handles with persistent defaults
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
