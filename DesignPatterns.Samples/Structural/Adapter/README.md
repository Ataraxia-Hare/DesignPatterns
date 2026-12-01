# Adapter Pattern

The Adapter pattern converts the interface of an existing class, the adaptee, into the interface that a client expects, the target. It is useful when integrating a legacy component or a third-party library whose API cannot be changed, without coupling the client to that component. However, an adapter must translate incompatible operations and semantics correctly; hiding a mismatch that cannot be translated faithfully can produce surprising behavior.

This sample includes two implementations:

- [`Adapter<TAdaptee>`](../../../DesignPatterns/Structural/Adapter/Adapter.cs): a base class for object adapters that hold an adaptee and expose it to derived adapters for delegation.
- [`AdapterRegistry<TTarget>`](../../../DesignPatterns/Structural/Adapter/AdapterRegistry.cs): a thread-safe manager that chooses a factory based on the run-time type of an adaptee and creates an adapter for a common target.

The implementations use these roles:

| Role | Member | Description |
| --- | --- | --- |
| Target | `ITemperatureSensor`, `INotifier` | The interface the clients depend on. An adapter implements it so the client can use adapted and native objects uniformly. |
| Adaptee | `FahrenheitThermometer`, `MailClient`, `SmsGateway`, `ChatBot` | An existing type with an incompatible interface. The adapter delegates to it without changing it. |
| Adapter | `FahrenheitThermometerAdapter`, `MailNotifier`, `SmsNotifier`, `ChatNotifier` | Implements the target and translates its operations into calls on the adaptee. |
| Adaptee access | `Adapter<TAdaptee>.Adaptee` | A protected reference to the original object. It is not copied, and changes to it remain visible to the adapter. |
| Client | `Thermostat`, notifier clients in `AdapterRegistrySample` | Uses only the target interface, not the concrete adapters or adaptee types. |
| Adapter manager | `AdapterRegistry<TTarget>` | Selects and creates the adapter for an object when the client does not know its concrete type. |

## Object Adapter

In [`AdapterSample.cs`](AdapterSample.cs), a thermostat expects a Celsius sensor, while an old thermometer reports Fahrenheit and signals a missing reading with a sentinel value. The adapter translates both the unit and the error convention (abridged):

```csharp
private sealed class FahrenheitThermometerAdapter
    : Adapter<FahrenheitThermometer>, ITemperatureSensor
{
    public FahrenheitThermometerAdapter(FahrenheitThermometer thermometer) : base(thermometer)
    {
    }

    public double ReadCelsius()
    {
        var fahrenheit = Adaptee.ReadFahrenheit();
        if (fahrenheit == FahrenheitThermometer.NoReading)
        {
            throw new InvalidOperationException("The thermometer has no reading.");
        }

        return (fahrenheit - 32) * 5 / 9;
    }
}
```

The thermostat receives either a native `DigitalSensor` or the adapter as an `ITemperatureSensor`. Updating the original thermometer changes the next reading through the same adapter; the adapter does not take ownership of or dispose the thermometer.

## Adapter Registry

[`AdapterRegistrySample.cs`](AdapterRegistrySample.cs) integrates three unrelated notification libraries. Each registration describes one adaptee type, and the registry can adapt a heterogeneous collection without the client branching on concrete types:

```csharp
var notifiers = new AdapterRegistry<INotifier>();
notifiers.Register<MailClient>(client => new MailNotifier(client, "ops@example.com"));
notifiers.Register<SmsGateway>(gateway => new SmsNotifier(gateway, "+1-555-0100"));
notifiers.Register<ChatBot>(bot => new ChatNotifier(bot, "#alerts"));

foreach (var channel in channels)
{
    notifiers.Adapt(channel).Send("Deployment finished");
}
```

An `AuditedMailClient` uses the `MailClient` registration because it has no more-specific registration of its own. `TryAdapt` lets the client skip an unsupported `FaxMachine`, while `Adapt` reports the missing registration with an `InvalidOperationException`. Re-registering a `ChatBot` replaces its factory, and `Unregister<ChatBot>()` removes it. A native object that already implements `INotifier` can also be returned as-is by registering an identity factory for `INotifier`.

`Adapter<TAdaptee>` supports the object adapter through composition. A class adapter (which derives from an adaptee) or a two-way adapter (which implements both sides) can be written without additional support from this library.

## Behavior Notes

- The registry checks the run-time class hierarchy first, from most-derived to base class but excluding `object`. A matching class registration takes precedence over interface registrations.
- If no class registration applies, the registry checks implemented interfaces. A more-derived registered interface wins over its base interface. Registrations for multiple unrelated interfaces are ambiguous and throw `InvalidOperationException`; an exact class registration can resolve the choice.
- A registration for `object` is the final fallback. Type variance is not considered.
- Every successful `Adapt` or `TryAdapt` call invokes its factory; adapters are not cached. A factory exception propagates, and a factory that returns `null` is reported as an error rather than as a missing registration.
- `TryAdapt` returns `false` only when there is no applicable registration. It still throws for an ambiguous choice or a null result from a factory. A null adaptee is rejected by both lookup methods.
- Registry operations are thread-safe, but factories and adapters must be safe for concurrent calls when shared. The base adapter adds no synchronization and does not dispose its adaptee.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Adapter examples print:

```text
-- Use native and adapted sensors alike --
living room: 21.5 C, heating off
garage: 15.0 C, heating on
-- Follow the adaptee --
garage: 25.0 C, heating off
-- Convert errors --
Caught: The thermometer has no reading.
-- Adapt by the type of the object --
Registered adapters: 3
[mail] To: ops@example.com | Subject: Notification | Deployment finished
[sms] +1-555-0100: Deployment finished
[chat] #alerts: Deployment finished
-- Use the registration of a base class --
Adapter: MailNotifier
[audit] a mail is about to be sent
[mail] To: ops@example.com | Subject: Notification | Backup finished
-- Skip objects without an adapter --
[sms] +1-555-0100: Disk is almost full
FaxMachine: no adapter is registered, skipped.
[chat] #alerts: Disk is almost full
Adapt threw InvalidOperationException: No adapter is registered for objects of type DesignPatterns.Samples.Structural.AdapterRegistrySample+FaxMachine.
-- Replace and remove registrations --
[chat] #alerts: Release candidate is ready
[chat] #releases: Release candidate is ready
Removed the registration for ChatBot: True
ChatBot can still be adapted: False
Registered adapters: 2
-- Objects that already implement the target --
Adapt returned the same object: True
[console] Hello from a native notifier
-- Concurrent adaptation --
Threads adapting concurrently: 8
Distinct adapters observed: 8
```

The first example lets the thermostat use native and legacy sensors through one target interface. The second routes unrelated notification clients to their adapters, handles unsupported objects, and demonstrates replacement, identity adaptation, and concurrent use of the registry.
