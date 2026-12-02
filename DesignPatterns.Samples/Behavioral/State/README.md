# State Pattern

The State pattern lets a context change its behavior when its current state changes. The context delegates requests to a state object instead of selecting behavior through a growing conditional. Concrete states can request transitions through the context's domain methods, so callers keep using the same operations.

This implementation includes:

- [`IState<TContext>`](../../../DesignPatterns/Behavioral/State/IState.cs): a contravariant contract for handling one synchronous request with a typed context.
- [`State<TContext>`](../../../DesignPatterns/Behavioral/State/State.cs): an optional base class that rejects a null context before invoking `OnHandle`.
- [`StateContext<TState>`](../../../DesignPatterns/Behavioral/State/StateContext.cs): a base class that retains the current state and exposes protected `CurrentState` and `ChangeState` members.

| Role | Sample member | Description |
| --- | --- | --- |
| Client | `Run()` | Creates a context and invokes its domain operations. |
| Context | `Turnstile`, `Player` | Retains context-specific data and delegates requests to the current state. |
| State contract | `IState<Turnstile>`, `IPlaybackState` | Defines the state-dependent operations. |
| Concrete state | `LockedState`, `UnlockedState`, `StoppedState`, `PlayingState`, `PausedState` | Implements behavior and requests transitions through context methods. |

## Turnstile Requests

[`StateSample.cs`](StateSample.cs) handles the same `Pass()` request differently depending on whether a coin has unlocked the turnstile:

```csharp
var turnstile = new Turnstile();
turnstile.Pass();
turnstile.InsertCoin();
turnstile.Pass();
turnstile.Pass();
```

`Turnstile` derives from `StateContext<IState<Turnstile>>` and delegates `Pass()` to `CurrentState.Handle(this)`. Inserting a coin selects `UnlockedState`. A successful passage increments data held by the context, and the unlocked state asks the context to lock again. The next `Pass()` is blocked without changing the caller's code.

The states are stateless shared instances; the passage count belongs to each turnstile. The example focuses on passage behavior rather than payment accounting.

## Domain-Specific Operations

[`StateContextSample.cs`](StateContextSample.cs) uses a custom `IPlaybackState` contract with `TogglePlayback` and `Stop` operations:

```csharp
var player = new Player();
player.TogglePlayback(); // Stopped -> Playing
player.TogglePlayback(); // Playing -> Paused
player.TogglePlayback(); // Paused -> Playing
player.Stop();           // Playing -> Stopped
player.Stop();           // Reports that playback is already stopped
```

`Player` derives from `StateContext<IPlaybackState>`. It delegates each operation without checking a state name or enum; the selected state determines both the behavior and the next state. For example, toggling starts, pauses or resumes playback, while stopping an already stopped player reports that condition without a transition.

Use a domain-specific state interface when operations need arguments, results or several distinct methods. The generic context does not require `IState<TContext>`, and the protected transition method lets the concrete context decide which transitions to expose.

## Behavior Notes

- Initial states and replacements must be non-null reference types. Null arguments throw `ArgumentNullException` with the parameter names `initialState` or `state`; a rejected transition leaves the current state unchanged.
- `State<TContext>.Handle(null)` throws `ArgumentNullException` for `context` without invoking `OnHandle`. Valid requests invoke the hook once with the exact original context. Direct implementations of `IState<TContext>` must honor that contract themselves.
- Construction and `ChangeState` only retain a reference. They do not execute handlers, invoke entry/exit callbacks, compare states by value, copy states or dispose them. Passing the current state is allowed.
- Transitions take effect immediately but do not interrupt a handler or automatically redispatch its request. The next delegated operation uses the replacement state. An operation that needs a stable state across several calls should capture `CurrentState` once.
- Exceptions propagate unchanged. Transitions and other effects completed before a failure are not rolled back; concrete behavior is responsible for validation and failure recovery.
- The context does not enforce a transition graph or add synchronization. State reuse, sharing, reentrancy and thread safety are responsibilities of the concrete context and states. Store per-context data on the context when sharing stateless states.
- Unlike Strategy, where a caller typically selects an interchangeable algorithm, State models an evolving context whose state-specific behavior can itself drive the next transition.

## Run the Samples

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The State examples print:

```text
-- State-dependent turnstile requests --
Passage blocked; insert a coin.
Coin accepted.
Passage allowed; turnstile locked again.
Passage blocked; insert a coin.
Successful passages: 1
-- Domain-specific playback states --
Initial: Stopped
Play: Playing
Pause: Paused
Resume: Playing
Stop: Stopped
Playback is already stopped.
Stop again: Stopped
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/State/) cover validation, exact-instance dispatch, repeated requests, contravariance, external and state-driven transitions, cycles, shared states with independent contexts, exception propagation and recovery, and custom state contracts.
