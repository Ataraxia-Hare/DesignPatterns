# Builder Pattern

The Builder pattern separates the construction of a complex object from its representation, so the same construction process can create different representations. The product is assembled step by step and handed out only once it is complete, which keeps unfinished objects away from callers. It can be useful when an object has many optional parts, when its parts must satisfy rules that are checked as a whole, or when an immutable object would otherwise need a long constructor parameter list, such as a document made of optional sections or an order with several optional settings. However, a simple object does not need a builder; if a constructor or an object initializer is enough, use it instead.

This sample includes an interface and a base class:

- [`IBuilder<TProduct>`](../../../DesignPatterns/Creational/Builder/IBuilder.cs): the life cycle that all builders share. `Build()` completes the product and `Reset()` discards the parts supplied so far. The steps that supply the parts are not part of it because they depend on the product.
- [`Builder<TProduct>`](../../../DesignPatterns/Creational/Builder/Builder.cs): an abstract base class that implements `IBuilder<TProduct>`. Derived classes add the steps and implement `CreateProduct()`, and the base class takes care of the life cycle.

The base class uses these roles:

| Role | Member | Description |
| --- | --- | --- |
| Product | `TProduct` | The complex object that is built. It must be a reference type. |
| Builder operation | `Build()` | A public template method that obtains the product, calls `OnBuild(product)`, resets the builder and returns the product. |
| Builder operation | `Reset()` | A public method that discards the product under construction and calls `OnReset()`. |
| Factory method | `CreateProduct()` | A protected abstract method that derived classes implement to create the product, either empty or assembled from the parts they keep. |
| Product access | `Product` | A protected property with the product under construction. It calls the factory method the first time it is needed. |
| Hooks | `OnBuild(product)`, `OnReset()` | Protected virtual methods to validate and finalize the product, and to discard the parts kept by the derived class. They do nothing by default. |

The steps are declared by the derived class, and a director that scripts them depends on the same domain, so the library contains neither. The samples below show both.

## Fluent Builder

In [`BuilderSample.cs`](BuilderSample.cs), `PizzaBuilder` inherits from `Builder<Pizza>` and keeps the parts in its own fields:

```csharp
private sealed class PizzaBuilder : Builder<Pizza>
{
    private readonly List<string> _toppings = new();
    private PizzaSize? _size;

    public PizzaBuilder WithSize(PizzaSize size)
    {
        _size = size;
        return this;
    }

    public PizzaBuilder AddTopping(string topping)
    {
        _toppings.Add(topping);
        return this;
    }

    protected override Pizza CreateProduct()
    {
        // The pizza is immutable, so it is assembled from the parts supplied by the steps once Build is called.
        if (_size == null)
        {
            throw new InvalidOperationException("A pizza needs a size.");
        }

        return new Pizza(_size.Value, _toppings.ToArray());
    }

    protected override void OnReset()
    {
        _size = null;
        _toppings.Clear();
    }
}
```

Each step returns the builder, so the calls can be chained: `builder.WithSize(PizzaSize.Medium).AddTopping("mozzarella").AddTopping("basil").Build()`. `Pizza` is immutable, so the steps only store the parts, and `CreateProduct()` assembles the pizza when `Build()` is called and rejects parts that are not enough. After the pizza is built, `OnReset()` clears the fields, so the same builder starts the next pizza from scratch. The pizza receives a copy of the toppings, so clearing the list does not change the pizza that was just returned.

If `Build()` throws, the builder keeps the parts supplied so far. The sample adds a topping, is rejected because no size was given, supplies the size and builds again: the topping is still there. `Reset()` discards the parts instead.

## Director and Multiple Representations

[`DirectorSample.cs`](DirectorSample.cs) builds cars in two representations. The steps are declared in an interface of their own that extends `IBuilder<TProduct>`, so a director does not depend on what is built (abridged):

```csharp
private interface ICarBuilder<out TProduct> : IBuilder<TProduct>
{
    ICarBuilder<TProduct> SetSeats(int seats);

    ICarBuilder<TProduct> SetEngine(string engine);

    ICarBuilder<TProduct> AddGps();
}

private sealed class CarBuilder : Builder<Car>, ICarBuilder<Car>
{
    public ICarBuilder<Car> SetSeats(int seats)
    {
        Product.Seats = seats;
        return this;
    }

    // SetEngine and AddGps are implemented in the same way.

    protected override Car CreateProduct()
    {
        return new Car();
    }
}

private sealed class CarDirector
{
    public TProduct ConstructSportsCar<TProduct>(ICarBuilder<TProduct> builder)
    {
        builder.Reset();
        return builder.SetSeats(2).SetEngine("V8").AddGps().Build();
    }
}
```

`CarBuilder` creates a `Car`, while `CarManualBuilder` creates a `CarManual`, whose sections describe how to use that car: the step `SetSeats(2)` sets the seat count in the former and adds the section `adjust the 2 seats` to the latter. `CarDirector` depends only on `ICarBuilder<TProduct>`. It knows which steps make a sports car or a city car, but not what is built, so passing a different builder gives a different representation of the same construction process. The director calls `Reset()` first, in case parts of an abandoned product are left in the builder it receives.

These builders keep the parts in the product itself: a step modifies `Product`, which `CreateProduct()` creates empty the first time it is needed. A director needs to know the steps of a particular domain, so the library has no base class for it and `CarDirector` lives in the sample.

## Holding the Parts

A derived class can keep the parts supplied so far in one of two ways:

| Approach | Used by | How it works |
| --- | --- | --- |
| In the fields of the builder | `PizzaBuilder` | The steps only store the parts. `CreateProduct()` assembles the product when `Build()` is called and throws `InvalidOperationException` if the parts are not enough, and `OnReset()` clears the fields. It suits immutable products. |
| In the product | `CarBuilder`, `CarManualBuilder` | The steps modify `Product`, which `CreateProduct()` creates empty the first time it is needed. `OnBuild(product)` can validate and finalize it. It suits mutable products. |

## Behavior Notes

- `Build()` resets the builder after it completes the product, so the returned product is independent of the next one.
- If `CreateProduct()` or `OnBuild()` throws, the exception reaches the caller of `Build()` and the builder is left as it was before the call: the parts supplied so far are kept and `OnReset()` is not called, so the missing parts can be supplied and `Build()` can be called again.
- If the factory method returns `null`, `Build()` and `Product` throw an `InvalidOperationException` that names the builder instead of returning `null`.
- `CreateProduct()` must not read `Product`, because that would call `CreateProduct()` again.
- A builder holds the state of the product under construction, so it is **not thread-safe**. Do not share an instance between threads without external synchronization.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Builder examples print:

```text
Built: Medium pizza with mozzarella, basil
Built: Large pizza with pepperoni
Rejected: A pizza needs a size.
Built: Small pizza with mushrooms
Built: Small pizza with no toppings
Car: 2 seats, V8 engine, GPS
Manual: adjust the 2 seats; start the V8 engine; use the GPS
Car: 4 seats, electric engine
Manual: adjust the 4 seats; start the electric engine
```

The first two lines come from one builder that creates two pizzas in a row. The third line shows that a pizza without a size is rejected, and the fourth shows that the topping supplied before the rejection is still there when the size is added. The fifth shows that `Reset()` discarded both the size and the topping that were supplied before it. The Director example then builds a sports car and a city car with the same director, each as a `Car` and as a `CarManual`.
