# Singleton Pattern

The Singleton pattern ensures that a type has one shared instance within a process and provides a single access point to it. It can be useful when several parts of an application must share the same state or resource, such as process-wide configuration, a cache, or a coordinator. However, singletons introduce global state and hidden dependencies, so avoid using them solely for convenient access.

This sample includes two implementations:

- [`Singleton<T>`](../../../DesignPatterns/Creational/Singleton/Singleton.cs): lazily creates an instance and is suitable when callers can ensure that first access is not concurrent.
- [`ThreadSafeSingleton<T>`](../../../DesignPatterns/Creational/Singleton/ThreadSafeSingleton.cs): uses `Lazy<T>` to ensure that concurrent first access creates only one instance.

## Basic Singleton

In [`SingletonSample.cs`](SingletonSample.cs), `CaseSingleton` inherits from `Singleton<CaseSingleton>`:

```csharp
private class CaseSingleton : Singleton<CaseSingleton>
{
    protected override void OnCreate()
    {
        Console.WriteLine("CaseSingleton instance created.");
    }

    public void DoSomething()
    {
        Console.WriteLine("Doing something in CaseSingleton.");
    }
}
```

The base class exposes the instance through the static `Instance` property. The first access creates the instance and calls `OnCreate()` before returning it; subsequent accesses reuse that instance without calling the initialization hook again. The derived type is passed as the generic argument, so each concrete singleton type has its own static instance.

This implementation is **not thread-safe**: concurrent first accesses may create multiple objects. Use the thread-safe implementation below if concurrent access is possible.

## Thread-Safe Singleton

[`ThreadSafeSingletonSample.cs`](ThreadSafeSingletonSample.cs) uses a `Barrier` to start eight threads together so they compete for the first access:

```csharp
startSignal.SignalAndWait();
instances[index] = CaseThreadSafeSingleton.Instance;
```

`ThreadSafeSingleton<T>` uses `Lazy<T>` with the `ExecutionAndPublication` mode, so construction and `OnCreate()` run only once. Other threads wait until initialization is complete before receiving the instance. The sample prints the number of concurrent threads, the number of distinct instances observed, and the number of constructor calls. Normally, both the distinct instance count and constructor call count should be `1`.

If the constructor or `OnCreate()` throws, `Lazy<T>` caches the exception and rethrows it on subsequent accesses. Do not access `Instance` recursively from `OnCreate()`; doing so throws an `InvalidOperationException`.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the basic and thread-safe Singleton examples in sequence. In the basic example, `CaseSingleton instance created.` is printed only once. The thread-safe example shows that all competing threads receive the same instance.