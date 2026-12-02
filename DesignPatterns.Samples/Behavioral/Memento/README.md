# Memento Pattern

The Memento pattern captures an object's state so it can be restored later without revealing that state to the caretaker. Unlike Command history, which retains reversible requests, Memento history retains opaque snapshots and asks the originator to restore them.

This implementation includes:

- [`IMemento`](../../../DesignPatterns/Behavioral/Memento/IMemento.cs): an opaque snapshot contract with no state-reading members.
- [`IOriginator`](../../../DesignPatterns/Behavioral/Memento/IOriginator.cs): the capture and restoration contract.
- [`Originator<TState>`](../../../DesignPatterns/Behavioral/Memento/Originator.cs): a base class that hides state in private snapshots and validates their ownership.
- [`MementoHistory`](../../../DesignPatterns/Behavioral/Memento/MementoHistory.cs): a caretaker bound to one originator with undo and redo stacks.

| Role | Sample member | Description |
| --- | --- | --- |
| Client | `Run()` | Changes the originator and decides when to capture or restore state. |
| Originator | `TaskBoard`, `TextEditor` | Defines the state representation and how to capture and restore it. |
| Memento | Private snapshots exposed only as `IMemento` | Retains a state without exposing it to clients or history. |
| Caretaker | The checkpoint variable, `MementoHistory` | Keeps snapshots without interpreting their contents. |

## Reusable Checkpoints for Mutable State

[`MementoSample.cs`](MementoSample.cs) captures a task board before editing its collection:

```csharp
IMemento checkpoint = board.CreateMemento();
board.Tasks.RemoveAt(0);
board.Tasks.Add("Done");
board.Restore(checkpoint);
```

`TaskBoard` copies its list in both `CaptureState()` and `RestoreState()`. Copying only on capture is insufficient: assigning the saved list directly during restoration would let later edits corrupt the checkpoint. Copying in both directions makes the same snapshot safe to restore repeatedly. Strings are immutable; if list elements were mutable objects, their state would need independent copies too.

The base class does not copy state automatically. It stores `TState` as supplied by the derived class inside a private implementation of `IMemento`. A memento belongs to the exact originator instance that created it; even another instance of the same type cannot restore it. Applications that do not use the base class can implement `IOriginator` and `IMemento` directly.

## Text and Cursor History

[`MementoHistorySample.cs`](MementoHistorySample.cs) records a checkpoint immediately before each edit:

```csharp
var history = new MementoHistory(editor);
history.Save();
editor.ReplaceText("Hello");
history.Save();
editor.ReplaceText("Hello, world!");
history.Undo();
history.Redo();
```

The editor captures text and cursor position together in a value tuple. Undo first captures the current state for redo, then restores the latest saved checkpoint. Redo captures the current state for undo and restores the latest undone state. Neither operation replays an edit or needs to know what the state contains.

## Behavior Notes

- Constructing an originator or history does not capture or restore anything. `CreateMemento()` captures without changing live state; `Restore()` does not consume the memento.
- `Originator<TState>.Restore(null)` throws `ArgumentNullException`. Foreign or custom mementos throw `ArgumentException` before the restore hook runs. Nullable `TState` values are valid and still produce a non-null memento.
- `MementoHistory` rejects a null originator. `Save()` records every checkpoint, including duplicate states, and clears redo only after capture succeeds. Call it **before**, not after, an edit.
- Edits remain the caller's responsibility. If an edit fails after a successful save, that checkpoint remains and redo has already been cleared. This caretaker does not provide an atomic save-and-edit transaction.
- `UndoCount`, `RedoCount`, `CanUndo` and `CanRedo` describe available checkpoints. Empty undo or redo throws `InvalidOperationException` without calling the originator.
- Undo and redo capture the live state at the time of the operation, including changes made outside history. Such changes alone do not discard redo; call `Save()` before a new edit to create a replacement branch.
- Failed capture or restoration leaves both history stacks unchanged and exceptions propagate unchanged. A custom originator returning a null memento causes `InvalidOperationException`. Failed operations can be retried if the originator leaves its state and snapshots unchanged on failure.
- The caretaker cannot roll back partial effects from a failing originator. Capture must not modify live state, and restoration should prepare and validate replacement state before applying changes.
- `Clear()` forgets both stacks without changing live state or invoking the originator. History is unbounded, retains snapshots until discarded or cleared, and never copies or disposes them.
- History is not thread-safe. Mutating the same history from a capture or restore callback throws `InvalidOperationException`; read-only properties report pre-operation counts. The base originator performs no synchronization, and its hooks must not recursively capture or restore the same originator.

## Run the Samples

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Memento examples print:

```text
-- Capture an opaque board checkpoint --
Original board: Backlog, In progress
After edits: In progress, Done
-- Restore a mutable collection without sharing snapshot state --
Restored board: Backlog, In progress
Edit restored board: Backlog, In progress, Review
Restored again: Backlog, In progress
-- Save state before each text edit --
Initial: "" (cursor: 0, undo: 0, redo: 0)
First edit: "Hello" (cursor: 5, undo: 1, redo: 0)
Second edit: "Hello, world!" (cursor: 13, undo: 2, redo: 0)
-- Undo and redo text and cursor together --
Undo: "Hello" (cursor: 5, undo: 1, redo: 1)
Redo: "Hello, world!" (cursor: 13, undo: 2, redo: 0)
-- A new checkpoint replaces the redo branch --
New edit: "Hello, snapshots!" (cursor: 17, undo: 2, redo: 0)
-- Forget snapshots without changing the editor --
Cleared: "Hello, snapshots!" (cursor: 17, undo: 0, redo: 0)
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/Memento/) cover opaque snapshot ownership, immutable and mutable state, reusable checkpoints, null states, undo/redo ordering, branch replacement, empty operations, clearing, exception recovery, invalid custom originators and callback reentrancy.
