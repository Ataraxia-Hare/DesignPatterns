# Decorator Pattern

The Decorator pattern attaches behavior to one object by wrapping it in another object that implements the same component interface. Clients continue to use the component interface and can combine responsibilities at run time by stacking decorators, without changing the component class or its clients. Unlike inheritance, decorators can be applied to a single instance, combined in different orders, and repeated. However, each decorator is a distinct object, so reference identity differs from the wrapped component, and every layer adds indirection.

This sample includes two implementations:

- [`IDecorator<TComponent>`](../../../DesignPatterns/Structural/Decorator/IDecorator.cs) and [`Decorator<TComponent>`](../../../DesignPatterns/Structural/Decorator/Decorator.cs): a covariant interface that exposes a wrapped component and a base class that stores it. The base class also provides `Unwrap(...)` and `GetLayers(...)` to inspect a stack.
- [`DecoratorPipeline<TComponent>`](../../../DesignPatterns/Structural/Decorator/DecoratorPipeline.cs): a thread-safe, reusable list of factories that assembles decorator stacks at run time.

The implementations use these roles:

| Role | Member | Description |
| --- | --- | --- |
| Component | `TComponent` | The shared interface implemented by a plain component and its decorators. |
| Concrete component | A class that implements `TComponent` | The object that does the underlying work. |
| Decorator contract | `IDecorator<TComponent>` | Exposes the component wrapped by a decorator so the stack can be inspected. |
| Decorator | A class derived from `Decorator<TComponent>` that also implements `TComponent` | Forwards component operations and adds behavior before or after them. |
| Stack inspection | `Unwrap(component)`, `GetLayers(component)` | Finds the innermost component or returns a read-only snapshot of all layers, outermost first. |
| Decorator pipeline | `DecoratorPipeline<TComponent>` | Applies factories from last-added to first-added, making the first-added decorator outermost. |

## Text Views

[`DecoratorSample.cs`](DecoratorSample.cs) starts with a plain `TextView`, then combines borders and line numbers in different orders:

```csharp
IView text = new TextView("Attach responsibilities\nto an object\ndynamically");

Print(new BorderDecorator(text));
Print(new BorderDecorator(new LineNumberDecorator(text)));
Print(new LineNumberDecorator(new BorderDecorator(text)));
```

The order changes the result: line numbers inside a border are enclosed by it, while line numbers outside a border also number the border edges. The sample applies the same border decorator twice and uses `GetLayers(...)` and `Unwrap(...)` to show the stack and its innermost component.

## Configurable Notification Channels

[`DecoratorPipelineSample.cs`](DecoratorPipelineSample.cs) builds a notification stack from a comma-separated configuration:

```csharp
var pipeline = CreatePipeline("slack, sms");
var alerts = pipeline.Apply(new EmailNotifier("ops@example.com"));
alerts.Send("Disk is almost full.");
```

The Slack decorator is outermost and sends first, followed by SMS and then the email component. The same pipeline creates a fresh stack around another email component. An empty configuration leaves the component unchanged.

## Behavior Notes

- Each decorator wraps the exact component passed to it; it does not copy, own, or dispose that component.
- Decorators may be stacked in any order, and the same decorator type may appear more than once. The result of composing layers depends on their order.
- `IDecorator<TComponent>` is covariant. A decorator that cannot derive from `Decorator<TComponent>` (for example, because it must derive from an abstract component class) can implement the interface directly.
- `Unwrap(...)` and `GetLayers(...)` follow only components that implement `IDecorator<TComponent>`. A malformed implementation that returns `null` is reported as an `InvalidOperationException`.
- `GetLayers(...)` eagerly returns a read-only snapshot ordered from outermost to innermost. The last element is the same instance returned by `Unwrap(...)`.
- A pipeline invokes its factories on every `Apply(...)`; it never caches stacks. The first factory added creates the outermost layer, and later additions do not alter stacks that were already created.
- Pipeline additions and snapshots are thread-safe. Factories run outside its lock, so shared factories must support concurrent calls; the thread safety of created decorators depends on those decorators and their components.
- A factory can return its input to omit a layer. If it returns `null`, `Apply(...)` throws `InvalidOperationException`; exceptions thrown by a factory propagate to the caller.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Decorator examples print:

```text
-- Plain component --
Attach responsibilities
to an object
dynamically
-- Border around the text --
+-------------------------+
| Attach responsibilities |
| to an object            |
| dynamically             |
+-------------------------+
-- Line numbers inside the border --
+----------------------------+
| 1: Attach responsibilities |
| 2: to an object            |
| 3: dynamically             |
+----------------------------+
-- Line numbers outside the border --
1: +-------------------------+
2: | Attach responsibilities |
3: | to an object            |
4: | dynamically             |
5: +-------------------------+
-- The same decorator twice --
+-----------------------------+
| +-------------------------+ |
| | Attach responsibilities | |
| | to an object            | |
| | dynamically             | |
| +-------------------------+ |
+-----------------------------+
-- Look through the layers --
Layers: BorderDecorator -> LineNumberDecorator -> TextView
The decorated view is the text view: False
The unwrapped view is the text view: True
-- Stack the decorators of a configuration --
Layers: SlackNotifier -> SmsNotifier -> EmailNotifier
[slack #alerts] Disk is almost full.
[sms +1 555 0100] Disk is almost full.
[email ops@example.com] Disk is almost full.
-- The first decorator added is the outermost --
Layers: SmsNotifier -> SlackNotifier -> EmailNotifier
[sms +1 555 0100] Disk is almost full.
[slack #alerts] Disk is almost full.
[email ops@example.com] Disk is almost full.
-- Reuse the pipeline for another component --
[slack #alerts] Build failed.
[sms +1 555 0100] Build failed.
[email dev@example.com] Build failed.
The two stacks share a layer: False
-- Configure no decorators --
[email ops@example.com] Disk is almost full.
The component is returned as it is: True
```

The text-view example shows how stacked responsibilities affect the rendered output. The notification example assembles channels from configuration and shows the pipeline's ordering and reuse behavior.
