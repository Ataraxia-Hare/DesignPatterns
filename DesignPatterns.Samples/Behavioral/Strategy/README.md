# Strategy Pattern

The Strategy pattern encapsulates a family of algorithms behind one contract. A context delegates work to the selected algorithm, and the client can replace that algorithm without changing the context or introducing algorithm-specific branches into it.

This implementation includes:

- [`IStrategy<TInput, TResult>`](../../../DesignPatterns/Behavioral/Strategy/IStrategy.cs): the synchronous algorithm contract, contravariant in its input and covariant in its result.
- [`StrategyContext<TInput, TResult>`](../../../DesignPatterns/Behavioral/Strategy/StrategyContext.cs): a reusable context with a required initial strategy, a replaceable `Strategy` property and an `Execute(input)` operation.
- [`DelegateStrategy<TInput, TResult>`](../../../DesignPatterns/Behavioral/Strategy/DelegateStrategy.cs): an adapter for supplying a `Func<TInput, TResult>` instead of writing a strategy class.

| Role | Sample member | Description |
| --- | --- | --- |
| Client | `Run()` | Chooses and replaces algorithms. |
| Context | `StrategyContext<Parcel, decimal>` | Delegates a shipping quote to the currently selected algorithm. |
| Strategy contract | `IStrategy<Parcel, decimal>` | Defines the input and result shared by shipping algorithms. |
| Concrete strategies | `StandardShippingStrategy`, `ExpressShippingStrategy` | Calculate quotes using different pricing rules. |
| Delegate strategy | `DelegateStrategy<decimal, decimal>` | Supplies interchangeable discount calculations. |

## Shipping Algorithms

[`StrategySample.cs`](StrategySample.cs) calculates shipping quotes for the same parcel, switching between standard and express delivery:

```csharp
var parcel = new Parcel(2m);
var standard = new StandardShippingStrategy();
var context = new StrategyContext<Parcel, decimal>(standard);

var standardQuote = context.Execute(parcel);
context.Strategy = new ExpressShippingStrategy();
var expressQuote = context.Execute(parcel);
context.Strategy = standard;
var standardAgain = context.Execute(parcel);
```

Standard shipping costs `5 + weight * 1.5`; express shipping costs `10 + weight * 3`. The context knows neither formula. The sample strategies validate their input, while the parcel validates that its weight is positive. The client can select the original strategy again without recreating it or the context.

## Delegate-Based Discounts

[`DelegateStrategySample.cs`](DelegateStrategySample.cs) starts without a discount and switches to percentage and fixed-amount discount algorithms:

```csharp
var context = new StrategyContext<decimal, decimal>(
    new DelegateStrategy<decimal, decimal>(subtotal => subtotal));

context.Strategy = new DelegateStrategy<decimal, decimal>(subtotal => subtotal * 0.9m);
var discounted = context.Execute(100m);

var discount = 15m;
context.Strategy = new DelegateStrategy<decimal, decimal>(
    subtotal => Math.Max(0m, subtotal - discount));
var firstQuote = context.Execute(100m);
discount = 25m;
var updatedQuote = context.Execute(100m);
```

The fixed discount is captured by reference, not snapshotted. Changing it affects the next execution of the same delegate strategy. Its algorithm also prevents the final price from becoming negative; that business rule belongs to the algorithm, not the generic context.

## Behavior Notes

- The initial strategy, replacement strategy and delegate must not be `null`; otherwise `ArgumentNullException` identifies `strategy`, `value` or `algorithm`, respectively. A rejected replacement leaves the current strategy unchanged.
- Construction and strategy selection do not execute algorithms. Assigning the current strategy is allowed, and each `Execute` call invokes the selected strategy exactly once.
- Inputs and results pass through unchanged, without cloning or caching. Value types and reference types are supported; acceptance of null input or null results is determined by the chosen types and concrete strategy.
- Strategies and delegates may retain mutable state. Several contexts can share a strategy, but changing one context's selection does not change another context's selection.
- Exceptions propagate unchanged. The context does not reset its strategy or roll back partial effects after a failure.
- A strategy may select a replacement during its own execution. That call finishes on the original instance, and subsequent calls use the replacement.
- Contexts do not own or dispose strategies. The caller manages their lifetime, including shared strategies and objects retained by delegate closures.
- Execution is synchronous. The context is not thread-safe, and strategy implementations are responsible for their own validation, side effects and thread safety.
- The client explicitly selects the algorithm; there is no automatic routing, registry or fallback. Unlike Command, Strategy selects how an operation is performed rather than storing a request for later execution or undo.

## Run the Samples

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Strategy examples print invariant numeric values:

```text
-- Choose a shipping algorithm --
Standard shipping (2 kg): 8.00
-- Switch algorithms without recreating the context --
Express shipping (2 kg): 16.00
Back to standard (2 kg): 8.00
-- Supply pricing algorithms as delegates --
Regular price: 100.00
Ten percent discount: 90.00
Fixed discount (15): 85.00
Updated captured discount (25): 75.00
Discount capped at subtotal: 0.00
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/Strategy/) cover argument validation, strategy identity and sharing, runtime switching, repeated execution without caching, reference and null forwarding, delegate captures, exception recovery, caller ownership and generic variance.
