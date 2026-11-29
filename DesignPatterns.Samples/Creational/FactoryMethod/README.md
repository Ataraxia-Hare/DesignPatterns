# Factory Method Pattern

The Factory Method pattern defines an operation for creating a product and lets subclasses decide which concrete type is instantiated. Code that uses the creator and its products depends only on abstractions, so a new product can be added by adding a subclass without changing the existing client code. It can be useful when a class cannot anticipate which objects it needs to create, such as an editor that opens different kinds of documents or an exporter that depends on the requested file format. However, it needs a creator subclass for every product variation; if the only thing that varies is how a product is instantiated, passing a `Func<T>` can be simpler.

This sample includes two implementations:

- [`Creator<TProduct>`](../../../DesignPatterns/Creational/FactoryMethod/Creator.cs): the factory method takes no arguments, so each creator subclass always produces the same kind of product.
- [`ParameterizedCreator<TParameter, TProduct>`](../../../DesignPatterns/Creational/FactoryMethod/ParameterizedCreator.cs): the factory method receives a parameter that tells it which product to create.

Both base classes use the same roles:

| Role | Member | Description |
| --- | --- | --- |
| Product | `TProduct` | The type returned to callers. It is typically an interface or an abstract class and must be a reference type. |
| Factory method | `CreateProduct()` | A protected abstract method that derived classes implement to instantiate the concrete product. |
| Creator operation | `Create()` | A public template method that calls the factory method, rejects `null`, calls `OnCreate(product)` and returns the product. |
| Hook | `OnCreate(product)` | A protected virtual method for initialization that applies to every product. It does nothing by default. |

## Basic Factory Method

In [`CreatorSample.cs`](CreatorSample.cs), the abstract `Editor` inherits from `Creator<IDocument>`, and `TextEditor` and `SpreadsheetEditor` decide which document they create (abridged):

```csharp
private abstract class Editor : Creator<IDocument>
{
    public void NewDocument()
    {
        var document = Create();
        document.Open();
    }

    protected override void OnCreate(IDocument product)
    {
        _openDocuments.Add(product);
        Console.WriteLine($"{GetType().Name} created {product.GetType().Name}.");
    }
}

private sealed class TextEditor : Editor
{
    protected override IDocument CreateProduct()
    {
        return new TextDocument();
    }
}
```

`NewDocument()` obtains its document through `Create()` and never refers to a concrete document type. `Create()` calls the factory method of the concrete editor and then `OnCreate()`, so the hook registers every document regardless of which editor created it.

Unlike `Singleton<T>`, a creator does not cache anything: every `Create()` call invokes the factory method again. That is why the sample prints two creations per editor.

## Parameterized Factory Method

[`ParameterizedCreatorSample.cs`](ParameterizedCreatorSample.cs) lets the caller name the product with a parameter. `ExporterCreator` returns the exporter that matches an `ExportFormat` (abridged):

```csharp
private sealed class ExporterCreator : ParameterizedCreator<ExportFormat, IExporter>
{
    protected override IExporter CreateProduct(ExportFormat format)
    {
        switch (format)
        {
            case ExportFormat.Csv:
                return new CsvExporter();
            case ExportFormat.Json:
                return new JsonExporter();
            default:
                throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported export format.");
        }
    }
}
```

The caller only needs the format: `creator.Create(ExportFormat.Json)`. The parameter is passed to the factory method unchanged and the base class does not validate it, so each creator decides which values it supports. The sample passes `(ExportFormat)42` to show that the `ArgumentOutOfRangeException` thrown by the factory method is propagated to the caller of `Create(...)` and that `OnCreate()` is not called for it.

## Behavior Notes

- If the factory method returns `null`, `Create(...)` throws an `InvalidOperationException` that names the creator instead of returning `null`.
- Exceptions thrown by the factory method or by `OnCreate()` reach the caller, and nothing is remembered: the next `Create(...)` call starts over with the factory method. This differs from `ThreadSafeSingleton<T>`, which caches the exception of a failed initialization.
- The base classes hold no state, so thread safety depends only on the factory method and the hook of the derived class.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Factory Method examples print:

```text
TextEditor created TextDocument.
Opening a text document.
TextEditor created TextDocument.
Opening a text document.
TextEditor has 2 open documents.
SpreadsheetEditor created SpreadsheetDocument.
Opening a spreadsheet document.
SpreadsheetEditor created SpreadsheetDocument.
Opening a spreadsheet document.
SpreadsheetEditor has 2 open documents.
ExporterCreator created CsvExporter.
Csv: alpha,beta,gamma
ExporterCreator created JsonExporter.
Json: ["alpha","beta","gamma"]
Unsupported format 42 rejected for parameter 'format'.
```

Each editor creates its own kind of document through the same `NewDocument()` operation, and `ExporterCreator` returns a different exporter for each supported format.
