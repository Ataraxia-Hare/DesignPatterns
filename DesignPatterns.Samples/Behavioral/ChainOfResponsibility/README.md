# Chain of Responsibility Pattern

The Chain of Responsibility pattern lets a sender submit a request without choosing its receiver. Each handler either accepts the request or passes it to its successor. This implementation stops at the first handler that accepts; it is not a pipeline that always runs every stage.

[`Handler<TRequest, TResult>`](../../../DesignPatterns/Behavioral/ChainOfResponsibility/Handler.cs) supplies the reusable traversal. Derive a concrete handler, implement `TryHandleCore`, and supply an optional successor to the base constructor. Callers use `TryHandle` and explicitly handle the case where no receiver accepts.

| Role | Sample member | Description |
| --- | --- | --- |
| Client | `Run()` | Builds the chain from the tail towards the head. |
| Sender | `Submit()` | Submits an expense without selecting a concrete approver. |
| Handler | `Handler<Expense, string>` | Tries handlers in order and returns the first successful result. |
| Concrete handler | `ExpenseApprover` | Accepts expenses within its configured limit and declines larger ones. |
| Request | `Expense` | Carries the description and amount being considered. |

## Expense Approval

[`ChainOfResponsibilitySample.cs`](ChainOfResponsibilitySample.cs) builds three approval levels:

```csharp
var director = new ExpenseApprover("Director", 10_000m);
var manager = new ExpenseApprover("Manager", 1_000m, director);
var teamLead = new ExpenseApprover("Team lead", 100m, manager);

if (teamLead.TryHandle(new Expense("Team lunch", 500m), out var approvedBy))
{
    Console.WriteLine($"Approved by {approvedBy}");
}
else
{
    Console.WriteLine("No approver can handle this expense");
}
```

The team lead accepts amounts up to and including 100, the manager up to 1,000, and the director up to 10,000. A 500 expense passes the team lead and stops at the manager; the director is not invoked. An expense above 10,000 is unhandled, not implicitly approved.

The sample also calls the manager directly for a small expense, then reuses the team-lead entry point. The same immutable tail can serve multiple callers; invoking it does not detach it or advance a shared cursor.

## Behavior Notes

- `TRequest` must be non-null; `TryHandle(null, out ...)` throws `ArgumentNullException` before any handler runs. Both reference-type and value-type requests and results are supported.
- Return `true` from `TryHandleCore` only when the local handler accepts the request. Return `false` to let the base class try its successor; do not forward manually.
- A successful result is returned unchanged. It can be a default value, including `null` when the result type permits it. The Boolean return value, not the result, indicates acceptance.
- If all handlers decline, `TryHandle` returns `false` and sets the result to `default(TResult)`, discarding outputs from declining callbacks.
- Links are fixed at construction, preventing cycles through this API. To change the order, construct a new head or chain; existing chains are unaffected. Traversal is iterative, so long chains do not add a stack frame per successor.
- Execution is synchronous. Reference-type requests and results are not cloned; requests, results and successors are never disposed by the base class.
- Exceptions propagate unchanged and stop traversal. There is no fallback after an exception and no rollback of partial effects. A declining callback should avoid effects that assume acceptance.
- The base class has no mutable traversal state or synchronization. Thread safety, reentrancy and repeatability depend on concrete handlers and requests.

## Run the Sample

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Chain of Responsibility example prints:

```text
-- Route expenses to the first eligible approver --
[Team lead] reviewing Office supplies
Office supplies: approved by Team lead
[Team lead] reviewing Team lunch
[Manager] reviewing Team lunch
Team lunch: approved by Manager
[Team lead] reviewing Conference
[Manager] reviewing Conference
[Director] reviewing Conference
Conference: approved by Director
[Team lead] reviewing New equipment
[Manager] reviewing New equipment
[Director] reviewing New equipment
New equipment: no approver can handle this expense
-- Enter the same chain at a different handler --
[Manager] reviewing Office supplies
Office supplies: approved by Manager
-- Reuse the original entry point --
[Team lead] reviewing Office supplies
Office supplies: approved by Team lead
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/ChainOfResponsibility/) cover ordered traversal, short-circuiting, unhandled requests, request and result identity, default and nullable results, value types, repeated requests, shared tails, unchanged exception propagation, recovery after failure, and chains with 50,001 handlers.
