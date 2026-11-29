# Proxy Pattern

The Proxy pattern provides a stand-in for another object, the real subject, that implements the same interface and controls every access to it. Clients use the proxy exactly as they would use the subject, while the proxy decides whether, when and how each operation reaches it. It can be useful to check permissions before an operation runs (protection proxy), to log, count or measure operations (logging or smart reference proxy), to cache results, or to postpone creating an expensive object until it is actually needed (virtual proxy). However, every proxied member adds a level of indirection, and because the proxy looks exactly like the subject, its extra behavior, such as a delay on first use or an exception for a denied operation, can surprise callers who do not know that a proxy is involved.

This sample includes two implementations:

- [`Proxy<TSubject>`](../../../DesignPatterns/Structural/Proxy/Proxy.cs): a base class that forwards operations to a subject passed to its constructor and runs overridable hooks before and after each of them.
- [`VirtualProxy<TSubject>`](../../../DesignPatterns/Structural/Proxy/VirtualProxy.cs): a `Proxy<TSubject>` that creates its subject in a factory method the first time an operation needs it, exactly once even when several threads need it at the same time.

The implementations use these roles:

| Role | Member | Description |
| --- | --- | --- |
| Subject | `TSubject` | The interface that both the real subject and the proxy implement, so that clients cannot tell them apart. |
| Real subject | A class that implements `TSubject` | The object that does the actual work. It knows nothing about the proxy. |
| Proxy | A class derived from `Proxy<TSubject>` that also implements `TSubject` | Forwards each member through `Invoke(...)`, for example `public string Load(string name) => Invoke(subject => subject.Load(name));`. |
| Forwarding operation | `Invoke(operation, operationName)` | A protected template method that runs `OnInvoking`, the operation on the subject, and then `OnInvoked` or `OnInvocationFailed`. `operationName` defaults to the name of the calling member. |
| Hooks | `OnInvoking`, `OnInvoked`, `OnInvocationFailed` | Protected virtual methods that do nothing by default. Throw from `OnInvoking` to deny an operation. |
| Virtual proxy | A class derived from `VirtualProxy<TSubject>` | Implements `CreateSubject()` to create the real subject on first use. `IsSubjectCreated` reports whether that has happened. |

## Protection and Logging Proxy

In [`ProxySample.cs`](ProxySample.cs), `DocumentRepository` is the real subject and `AuditedDocumentRepository` controls the access of one user to it (abridged):

```csharp
private interface IDocumentRepository
{
    string Load(string name);

    void Save(string name, string content);
}

private sealed class AuditedDocumentRepository : Proxy<IDocumentRepository>, IDocumentRepository
{
    public string Load(string name) => Invoke(repository => repository.Load(name));

    public void Save(string name, string content) => Invoke(repository => repository.Save(name, content));

    protected override void OnInvoking(string operationName)
    {
        if (operationName == nameof(Save) && !_canEdit)
        {
            Console.WriteLine($"[audit] {_user}: {operationName} denied");
            throw new UnauthorizedAccessException($"{_user} is not allowed to call {operationName}.");
        }

        Console.WriteLine($"[audit] {_user}: {operationName} started");
    }

    protected override void OnInvoked(string operationName)
    {
        Console.WriteLine($"[audit] {_user}: {operationName} succeeded");
    }

    protected override void OnInvocationFailed(string operationName, Exception exception)
    {
        Console.WriteLine($"[audit] {_user}: {operationName} failed ({exception.GetType().Name})");
    }
}
```

The client code only depends on `IDocumentRepository`. Two proxies share the same repository: one for `alice`, who can edit, and one for `bob`, who can only read.

```csharp
private static void Publish(IDocumentRepository repository, string content)
{
    repository.Save("handbook", content);
    Console.WriteLine($"Published: {repository.Load("handbook")}");
}
```

Each member of the proxy is a single call to `Invoke(...)`. Because `operationName` defaults to the name of the calling member, the hooks receive `Save` or `Load` and the proxy can recognize an operation with `nameof(Save)`.

When `alice` publishes, every operation is logged before and after it reaches the repository. When `bob` tries the same, `OnInvoking` throws, so the repository is never reached: the handbook keeps alice's text and the repository counts a single save. When the repository itself fails, as for the missing `roadmap` document, `OnInvocationFailed` logs the failure and the original `KeyNotFoundException` is rethrown to the caller.

## Virtual Proxy

[`VirtualProxySample.cs`](VirtualProxySample.cs) shows a gallery of images. Loading a `HighResolutionImage` is slow, so the gallery holds an `ImageProxy` for each image instead (abridged):

```csharp
private sealed class ImageProxy : VirtualProxy<IImage>, IImage
{
    public ImageProxy(string fileName, int width, int height)
    {
        FileName = fileName;
        Width = width;
        Height = height;
    }

    public string FileName { get; }

    public int Width { get; }

    public int Height { get; }

    public string Draw() => Invoke(image => image.Draw());

    protected override IImage CreateSubject()
    {
        return new HighResolutionImage(FileName, Width, Height);
    }
}
```

The proxy knows the file name and the size of the image up front, so it answers these members itself and the gallery can be laid out without loading anything. Only `Draw()` goes through `Invoke(...)`; the first call creates the image with `CreateSubject()` and later calls reuse it, so drawing `beach.png` twice loads it once.

The last example uses a `Barrier` to start eight threads together so they draw `forest.png` for the first time at the same time. The image is still loaded exactly once: the threads that arrive while it is loading wait for it and then use the same instance. `city.png` is never drawn, so it is never loaded.

## Behavior Notes

- Hooks run in a fixed order: `OnInvoking`, then the operation, then `OnInvoked` if it succeeded or `OnInvocationFailed` if it threw. If `OnInvoking` throws, the operation and the other hooks do not run.
- `OnInvocationFailed` cannot suppress a failure: the original exception is rethrown with its stack trace preserved. If the hook throws, its exception replaces the original one. An exception thrown by `OnInvoked` is propagated after the operation has already taken effect.
- The hooks identify an operation by name only. Pass `operationName` explicitly to tell overloads apart; the arguments of an operation are not available to the hooks.
- For an operation that returns a task, the hooks run when the task is returned, not when it completes.
- `Proxy<TSubject>` holds no mutable state and does not lock, so operations can be invoked from several threads at the same time as long as the subject and the hooks are thread-safe. Neither proxy disposes the subject.
- A virtual proxy creates its subject after `OnInvoking` allowed the operation, so a denied operation never creates it. If `CreateSubject()` throws or returns `null`, `OnInvocationFailed` is called and the exception is propagated; the failure is not cached, so the next operation tries again. Invoking an operation of the proxy from `CreateSubject()` throws an `InvalidOperationException`.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Proxy examples print:

```text
-- Forward to the real subject --
[audit] alice: Save started
[audit] alice: Save succeeded
[audit] alice: Load started
[audit] alice: Load succeeded
Published: Welcome to the team.
-- Deny access --
[audit] bob: Save denied
Caught: bob is not allowed to call Save.
Handbook in the repository: Welcome to the team.
Saves that reached the repository: 1
-- Failure in the real subject --
[audit] alice: Load started
[audit] alice: Load failed (KeyNotFoundException)
Caught: The document 'roadmap' does not exist.
-- Lay out without loading --
beach.png: 4000x3000
forest.png: 6000x4000
city.png: 8000x6000
Images loaded: 0
-- Load on first use --
beach.png loaded before Draw(): False
Loading beach.png from disk...
Drawing beach.png (4000x3000)
Drawing beach.png (4000x3000)
beach.png loaded after Draw(): True
Images loaded: 1
-- Concurrent first use --
Loading forest.png from disk...
Threads drawing forest.png concurrently: 8
Images loaded: 2
Never loaded: city.png
```

The protection proxy lets alice through, stops bob before the repository is reached, and reports a failure of the repository without hiding it. The virtual proxy loads an image only when it is drawn for the first time, once per image even under concurrent use, and never loads the image that is not drawn.
