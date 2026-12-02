# Command Pattern

The Command pattern encapsulates a request as an object, separating the invoker that triggers it from the receiver that performs the work. A command captures its receiver and arguments so a request can be queued, executed later or reversed without making the invoker depend on concrete receiver types.

This implementation includes:

- [`ICommand`](../../../DesignPatterns/Behavioral/Command/ICommand.cs): the synchronous execution contract.
- [`Command<TReceiver>`](../../../DesignPatterns/Behavioral/Command/Command.cs): a base class that stores a non-null receiver and leaves execution to concrete commands.
- [`IUndoableCommand`](../../../DesignPatterns/Behavioral/Command/IUndoableCommand.cs): an optional contract for reversing a successful execution.
- [`CommandHistory`](../../../DesignPatterns/Behavioral/Command/CommandHistory.cs): an invoker that records reversible requests and manages undo and redo stacks.

| Role | Sample member | Description |
| --- | --- | --- |
| Client | `Run()` | Creates receivers and commands and passes requests to an invoker. |
| Command contract | `ICommand`, `IUndoableCommand` | Lets invokers execute requests without knowing the receivers. |
| Concrete command | `SwitchOnCommand`, `SetBrightnessCommand`, `ReplaceTextCommand` | Captures request arguments and delegates work to its receiver. |
| Receiver | `Light`, `TextEditor` | Performs the underlying operation and holds application state. |
| Invoker | `RemoteControl`, `CommandHistory` | Queues requests or executes them while retaining undo state. |

## Queued Remote Control

[`CommandSample.cs`](CommandSample.cs) queues different requests for two lights:

```csharp
remote.Enqueue(new SwitchOnCommand(livingRoom));
remote.Enqueue(new SetBrightnessCommand(livingRoom, 40));
remote.Enqueue(new SwitchOnCommand(desk));
remote.Enqueue(new SwitchOffCommand(livingRoom));
remote.ExecuteAll();
```

Constructing and queuing commands does not touch the lights. The remote control knows only `ICommand`; each concrete command captures a receiver and, when needed, arguments such as brightness. Commands for the same light share the receiver rather than copying it. The sample queue removes a request only after successful execution; an exception propagates and leaves that request at the front of the queue.

## Text Editing with Undo and Redo

[`CommandHistorySample.cs`](CommandHistorySample.cs) uses a fresh reversible command for each edit:

```csharp
var history = new CommandHistory();
history.Execute(new ReplaceTextCommand(editor, "Hello"));
history.Execute(new ReplaceTextCommand(editor, "Hello, world!"));
history.Undo();
history.Redo();
```

`ReplaceTextCommand` captures the previous text at execution time, not construction time. Undo restores that text, and redo calls `Execute()` on the same command instance. A new successful edit after undo discards the redo branch. `Clear()` forgets both stacks without changing the document.

## Behavior Notes

- `Command<TReceiver>` stores the exact receiver supplied by the caller and rejects `null`. It never executes, copies, owns or disposes the receiver during construction. A concrete command can implement the interfaces directly if it cannot use the base class.
- Execution is synchronous. Repeatability, idempotency and thread safety are responsibilities of the concrete command and receiver; this API is not the UI-specific `System.Windows.Input.ICommand` contract.
- `CommandHistory` accepts only reversible commands. Undo uses reverse execution order; redo reapplies the most recently undone request first. `UndoCount`, `RedoCount`, `CanUndo` and `CanRedo` describe available history.
- `Execute(null)` throws `ArgumentNullException`. `Undo()` or `Redo()` with no available entry throws `InvalidOperationException`.
- History entries move only after the command returns successfully. A failed execute does not clear redo; a failed undo or redo retains the entry so it can be retried. Exceptions propagate unchanged.
- The history cannot reverse partial effects of a failed callback. For reliable retries, commands must leave their receiver and undo state unchanged when they fail.
- History stores command instances, not snapshots. Use a fresh command per request unless it supports multiple outstanding executions; do not mutate a command or receiver outside the history in ways that invalidate undo state. The sample edit command rejects execution while its previous execution is still outstanding.
- History is unbounded, retains its commands until entries are discarded or cleared, and never disposes them. It is not thread-safe. Mutating the same history from a command callback throws `InvalidOperationException`; read-only properties report the pre-operation state.

## Run the Samples

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Command examples print:

```text
-- Queue requests without executing them --
Living room is on before replay: False
Queued commands: 4
-- Invoke different commands through one contract --
[Living room] on
[Living room] brightness: 40%
[Desk] on
[Living room] off
Queued commands after replay: 0
-- Edit text through reversible commands --
Initial: "" (undo: 0, redo: 0)
First edit: "Hello" (undo: 1, redo: 0)
Second edit: "Hello, world!" (undo: 2, redo: 0)
-- Undo and redo the same request --
Undo: "Hello" (undo: 1, redo: 1)
Redo: "Hello, world!" (undo: 2, redo: 0)
-- A new edit replaces the redo branch --
Undo: "Hello" (undo: 1, redo: 1)
New edit: "Hello, commands!" (undo: 2, redo: 0)
-- Forget history without changing the document --
Cleared: "Hello, commands!" (undo: 0, redo: 0)
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/Command/) cover receiver binding, interface-based invocation, undo/redo ordering, branch replacement, empty operations, clearing, exception recovery and reentrancy.
