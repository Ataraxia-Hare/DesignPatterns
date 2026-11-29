# Abstract Factory Pattern

The Abstract Factory pattern provides an interface for creating families of related products without naming their concrete types. Client code depends only on the factory and on the abstract products, so replacing the factory replaces the whole family at once and the products are guaranteed to match each other. It can be useful for user interface toolkits that support several themes, or for database providers whose connections, commands and SQL dialects must belong together. However, adding a new kind of product affects every factory in the family; if only a single product varies, a [Factory Method](../FactoryMethod/README.md) is simpler.

This sample includes two implementations:

- [`AbstractFactory`](../../../DesignPatterns/Creational/AbstractFactory/AbstractFactory.cs): a base class for concrete factories. Each derived class represents one product family and registers a creator for every abstract product in the family.
- [`AbstractFactoryRegistry<TKey, TFactory>`](../../../DesignPatterns/Creational/AbstractFactory/AbstractFactoryRegistry.cs): a thread-safe registry that selects a factory by a key that is only known at runtime.

`AbstractFactory` uses the following roles:

| Role | Member | Description |
| --- | --- | --- |
| Abstract product | `TProduct` | The type that clients request, typically an interface or an abstract class. It must be a reference type. |
| Concrete factory | A class derived from `AbstractFactory` | Represents one product family and registers its creators, normally in its constructor. |
| Registration | `Register<TProduct>(Func<TProduct>)` | A protected method that binds an abstract product type to the creator of the concrete product. |
| Creation | `Create<TProduct>()` | A public method that invokes the registered creator and returns the product. |
| Query | `CanCreate<TProduct>()` | A public method that reports whether the family contains the product. |

## Product Families

In [`AbstractFactorySample.cs`](AbstractFactorySample.cs), `LightThemeFactory` and `DarkThemeFactory` each create a button and a dialog (abridged):

```csharp
private sealed class LightThemeFactory : AbstractFactory
{
    public LightThemeFactory()
    {
        Register<IButton>(() => new LightButton());
        Register<IDialog>(() => new LightDialog(Create<IButton>()));
    }
}

private static void RenderPage(AbstractFactory factory)
{
    Console.WriteLine($"  {factory.Create<IButton>().Render()}");
    Console.WriteLine($"  {factory.Create<IDialog>().Render()}");
}
```

`RenderPage` never refers to a concrete theme or product, so supporting another theme only needs another factory class. The dialog creator asks the same factory for its button, so a dialog is always combined with a button of its own family and the sample prints `Light dialog, confirm button: Light button` instead of a mixed result.

Always specify the product type when you register: write `Register<IButton>(() => new LightButton())`. If the type argument is inferred, the creator is registered under the concrete `LightButton` type and requests for `IButton` fail.

A creator runs on every `Create<TProduct>()` call, so by default each call returns a new product, unlike `Singleton<T>`. Return a captured instance from the creator when a product should be shared. `CanCreate<TProduct>()` tells whether a product belongs to the family; the sample uses it to show that `LightThemeFactory` cannot create an `ITooltip`.

## Choosing a Factory at Runtime

[`AbstractFactoryRegistrySample.cs`](AbstractFactoryRegistrySample.cs) selects a database provider by name. Its factories implement a hand-written `IDatabaseFactory` interface that creates a connection and a SQL dialect, much like ADO.NET's `DbProviderFactory` does for its providers (abridged):

```csharp
var registry = new AbstractFactoryRegistry<string, IDatabaseFactory>(StringComparer.OrdinalIgnoreCase);

registry.Register("sqlserver", new SqlServerFactory());
registry.Register("sqlite", () => new SqliteFactory());

var factory = registry.GetOrDefault(providerName);
```

`TFactory` can be any reference type: `AbstractFactory` itself, as in `AbstractFactoryRegistry<string, AbstractFactory>`, or an application-specific factory interface like the one above that exposes strongly typed `CreateXxx()` methods. The registry only maps keys to factories; it does not create products.

- `Register(key, factory)` stores an existing instance. `Register(key, Func<TFactory>)` stores a creator that is not invoked until the key is requested for the first time. The sample prints `SqlServerFactory created.` at registration time, but `SqliteFactory created.` only when `SQLITE` is requested.
- A creator runs at most once, even when several threads request the key at the same time: the other threads wait and receive the same factory. This is why `SQLITE` and `sqlite` return the same instance.
- The comparer passed to the constructor decides which keys are equal. `StringComparer.OrdinalIgnoreCase` makes the provider names case-insensitive; without a comparer, the default equality of `TKey` is used.
- `Get(key)` throws a `KeyNotFoundException` for an unknown key, whereas `GetOrDefault(key)` returns `null`, which the sample uses for `oracle`. `IsRegistered(key)` checks a key without invoking its creator.
- `Keys` returns a snapshot in an unspecified order, so the sample sorts it before printing.

## Behavior Notes

- `Create<TProduct>()` throws an `InvalidOperationException` that names the factory and the product type if no creator is registered for it, or if the creator returns `null`. Exceptions thrown by a creator reach the caller and nothing is remembered: the next call invokes the creator again.
- Products are matched by their exact registered type. A creator registered for `IButton` is not found when `LightButton` is requested, and vice versa.
- Registering the same product type twice throws an `InvalidOperationException`, and a `null` creator throws an `ArgumentNullException`.
- `AbstractFactory` does not synchronize registration. Register every product in the constructor of the derived class before the factory is shared; after that, `Create<TProduct>()` and `CanCreate<TProduct>()` only read state and can be called concurrently. The creators themselves must be thread-safe if they share state.
- `AbstractFactoryRegistry<TKey, TFactory>` is fully thread-safe. Like `ThreadSafeSingleton<T>`, it caches an exception thrown by a creator and rethrows it on every later request for that key. A creator that returns `null` or requests its own key causes an `InvalidOperationException`, which is cached in the same way. A duplicate key throws an `ArgumentException`, and `Unregister(key)` removes a key so that it can be registered again.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Abstract Factory examples print:

```text
Rendering the page with LightThemeFactory:
  Light button
  Light dialog, confirm button: Light button
Rendering the page with DarkThemeFactory:
  Dark button
  Dark dialog, confirm button: Dark button
LightThemeFactory can create ITooltip: False
SqlServerFactory created.
Registered providers: sqlite, sqlserver
Using provider 'SQLITE':
SqliteFactory created.
  [sqlite] SELECT * FROM users LIMIT 2
Using provider 'sqlserver':
  [sqlserver] SELECT TOP 2 * FROM users
Using provider 'sqlite':
  [sqlite] SELECT * FROM users LIMIT 2
Using provider 'oracle':
  No provider is registered for this name.
Same factory for 'SQLITE' and 'sqlite': True
```

Each theme factory renders a matching button and dialog through the same `RenderPage` method. The registry example creates `SqliteFactory` only on the first request for `SQLITE`, treats `SQLITE` and `sqlite` as the same key, and reports the unknown `oracle` provider without throwing an exception.
