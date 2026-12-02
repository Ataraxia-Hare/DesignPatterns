# Mediator Pattern

The Mediator pattern centralizes the interaction rules between a group of colleagues. Each colleague reports events to a mediator instead of depending on its peers; the concrete mediator decides which colleagues to update and in what order.

This implementation includes:

- [`IMediator<TNotification>`](../../../DesignPatterns/Behavioral/Mediator/IMediator.cs): a synchronous, contravariant notification contract.
- [`Mediator<TNotification>`](../../../DesignPatterns/Behavioral/Mediator/Mediator.cs): a base class that validates the sender and event before calling the concrete coordinator's `OnNotify` hook.
- [`Colleague<TNotification>`](../../../DesignPatterns/Behavioral/Mediator/Colleague.cs): a base class that binds a colleague to a non-null mediator and reports events with that colleague as the sender.

| Role | Sample member | Description |
| --- | --- | --- |
| Client | `Run()` | Creates a dialog and interacts with its controls. |
| Mediator contract | `IMediator<DialogEvent>` | Lets controls report events without knowing other controls. |
| Concrete mediator | `LoginDialog` | Owns the form's controls and centralizes their interaction rules. |
| Colleagues | `TextField`, `Button` | Hold their own state and report changes or clicks. |
| Notification | `DialogEvent` | Identifies the kind of event; the sender identifies its source. |

## Coordinating Form Controls

[`MediatorSample.cs`](MediatorSample.cs) models a login form without any UI framework:

```csharp
var dialog = new LoginDialog();
dialog.UserName.SetText("alice");
dialog.Password.SetText("demo-password");
dialog.Submit.Click();
dialog.Password.SetText(string.Empty);
```

Changing either field synchronously notifies `LoginDialog`. It reads both fields and enables submission only when neither is blank. The button reports a click without knowing the fields; the dialog updates its status using the current user name. Clearing the password disables submission again. This is a coordination demonstration, not an authentication implementation; it does not validate or log credentials.

The controls never hold references to each other. Only the concrete mediator knows their relationships, so a change to the interaction rules does not require changing the colleague classes. A second dialog uses separate colleagues and state.

## Behavior Notes

- `TNotification` must be non-null and can be an enum, another value type or a reference-type event carrying data. The interface is contravariant: a mediator accepting `object` can also be used as an `IMediator<string>`.
- `Mediator<TNotification>.Notify` rejects a null sender or event with `ArgumentNullException` before calling `OnNotify`. Valid arguments are forwarded exactly once without copying. Empty strings, default value-type events and undefined enum values are passed through; domain validation belongs to the concrete mediator.
- `Colleague<TNotification>` stores the exact mediator supplied at construction and never notifies it during construction. Its protected `Notify` rejects null events even with a custom interface implementation, and supplies `this` as the sender.
- Colleagues can use `IMediator<TNotification>` directly if they cannot inherit from the base class. Concrete mediators can also implement the interface directly, while preserving its non-null argument contract.
- There is no automatic registration, broadcast, filtering, deduplication or sender membership check. The concrete mediator decides how to route events and handle unsupported senders. This sample rejects unsupported sender/event combinations with `InvalidOperationException`.
- Delivery is synchronous. Exceptions propagate unchanged, and neither base class rolls back state changed before a failure. Nested notifications execute immediately; avoid feedback loops, for example by making mediator-driven control updates silent.
- The base classes do not own or dispose collaborators and hold no mutable coordination state. Thread safety and reentrancy depend on the concrete mediator and colleagues. The sample is single-threaded, and clicking a disabled button throws `InvalidOperationException`.

Unlike Command, which encapsulates an operation for an invoker, Mediator encapsulates interaction rules among peers. Unlike a general event bus or Observer subject, it need not broadcast events to subscribers. This API does not provide asynchronous request/response dispatch or dependency injection.

## Run the Sample

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Mediator example prints:

```text
-- Coordinate form controls through a mediator --
Initial: submit enabled = False; status = Waiting for credentials
User name entered: submit enabled = False; status = Waiting for credentials
Password entered: submit enabled = True; status = Ready to submit
-- A button reports an event without knowing the text fields --
Submitted: submit enabled = True; status = Submitted for alice
Password cleared: submit enabled = False; status = Waiting for credentials
-- Another dialog has independent colleagues and coordination state --
Second dialog: submit enabled = False; status = Waiting for credentials
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/Mediator/) cover null guards, original argument identity, value-type events, contravariance, repeated and nested delivery, exception propagation, mediator binding, sender state visibility and peer coordination through the interface.
