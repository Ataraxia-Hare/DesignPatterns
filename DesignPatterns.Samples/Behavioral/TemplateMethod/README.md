# Template Method Pattern

The Template Method pattern defines an algorithm's skeleton in a base class and lets subclasses customize individual steps without replacing their order. Unlike Strategy, which selects an interchangeable algorithm object through composition, Template Method varies steps through inheritance.

This implementation provides [`TemplateMethod<TInput, TResult>`](../../../DesignPatterns/Behavioral/TemplateMethod/TemplateMethod.cs). Its non-virtual `Execute(input)` always follows this sequence:

1. Reject a null input.
2. Call `OnExecuting(input)`, an optional preparation or domain-validation hook.
3. Call `ExecuteCore(input)`, the required algorithm-specific step.
4. Call `OnExecuted(input, result)`, an optional success hook.
5. Return the core result.

The hooks do nothing by default, so a subclass can implement only `ExecuteCore`.

| Role | Sample member | Description |
| --- | --- | --- |
| Abstract template | `TemplateMethod<TInput, TResult>` | Owns the public algorithm and fixes step ordering. |
| Shared specialization | `ReportTemplate` | Adds title validation and completion messages for every report format. |
| Concrete templates | `PlainTextReport`, `MarkdownReport` | Override the core step to render the same data in different formats. |
| Minimal specialization | `NormalizeKey` | Implements only the core step and inherits both no-op hooks. |
| Client | `Run()` | Executes different concrete templates through the same base type. |

## Reports with a Shared Workflow

[`TemplateMethodSample.cs`](TemplateMethodSample.cs) supplies the same report to two concrete templates:

```csharp
var report = new ReportData("Release tasks", new[] { "Implement pattern", "Add tests" });
TemplateMethod<ReportData, string> plainText = new PlainTextReport();
TemplateMethod<ReportData, string> markdown = new MarkdownReport();

Console.WriteLine(plainText.Execute(report));
Console.WriteLine(markdown.Execute(report));
```

Both use the preparation and success hooks implemented by `ReportTemplate`; only rendering varies. The inherited `Execute` method still controls the entire sequence. A separate `NormalizeKey` example shows that hooks are optional. The final example rejects a report with an empty title in the before hook, so neither rendering nor successful completion runs.

## Behavior Notes

- Construction never executes steps. Every call runs synchronously, with each reached step invoked exactly once.
- `Execute(null)` throws `ArgumentNullException` with parameter name `input` before invoking any step. Non-null strings, including empty strings, and value types, including their default value, are accepted by the base class. Domain validation belongs in the derived class.
- Every step receives the original input value, and the success hook and caller receive the core result without copying or replacement. Mutable reference-type inputs and results remain shared. Nullable result types may return null, which is also passed to the success hook.
- Exceptions from any step propagate unchanged and stop subsequent steps. A success-hook exception also prevents a result from being returned, even though the core operation has completed.
- `OnExecuted` is not a `finally` or cleanup hook. Steps must manage their own resources, and failed execution does not roll back earlier effects.
- Inputs and results are not owned, disposed or cached by the base class. Repeated and nested calls are not blocked, but safe reuse, reentrancy and thread safety depend on the concrete template and the objects it uses. No synchronization or retry policy is provided.

## Run the Sample

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Template Method example prints:

```text
-- Shared workflow, plain-text report --
Prepare report: Release tasks
Completed report: Release tasks
Release tasks
- Implement pattern
- Add tests
-- Same workflow, Markdown report --
Prepare report: Release tasks
Completed report: Release tasks
# Release tasks
* Implement pattern
* Add tests
-- Optional hooks can remain unchanged --
Normalized key: TEMPLATE METHOD
-- Domain validation stops the workflow --
Report rejected: input has no title.
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/TemplateMethod/) cover the non-virtual skeleton, step ordering, original input/result identity, default and independently overridden hooks, null inputs, value types, nullable results, exceptions at every step, retries, partial effects, repeated calls and nested execution.
