# Observer Pattern

The Observer pattern defines a one-to-many dependency: a subject announces changes through an observer contract instead of depending on concrete listeners. Clients can attach and detach observers at runtime without changing the subject.

This implementation includes:

- [`IObserver<TNotification>`](../../../DesignPatterns/Behavioral/Observer/IObserver.cs): the contravariant, synchronous `Update` contract for receiving pushed notifications.
- [`ISubject<TNotification>`](../../../DesignPatterns/Behavioral/Observer/ISubject.cs): the subscription contract with `Attach`, `Detach` and `ObserverCount`.
- [`Subject<TNotification>`](../../../DesignPatterns/Behavioral/Observer/Subject.cs): a base class that manages registrations and exposes protected `Notify` for concrete subjects.

| Role | Sample member | Description |
| --- | --- | --- |
| Client | `Run()` | Creates the station and observers and manages subscriptions through `ISubject<TemperatureReading>`. |
| Concrete subject | `WeatherStation` | Validates and stores a new reading before notifying its observers. |
| Notification | `TemperatureReading` | An immutable snapshot of the changed temperature. |
| Concrete observer | `TemperatureDisplay` | Displays each received temperature. |
| Concrete observer | `TemperatureStatistics` | Maintains an independent running average of the readings it receives. |

## Weather Station

[`ObserverSample.cs`](ObserverSample.cs) connects a weather station to a display and a statistics observer:

```csharp
var station = new WeatherStation();
ISubject<TemperatureReading> subscriptions = station;
var display = new TemperatureDisplay();
var statistics = new TemperatureStatistics();
subscriptions.Attach(display);
subscriptions.Attach(statistics);

station.SetTemperature(20m);
station.SetTemperature(22m);
subscriptions.Detach(display);
station.SetTemperature(24m);
```

The station knows only the observer contract. Both observers see the first two readings, but only statistics sees the third. Reattaching the display does not replay the current temperature; it receives only later notifications, after statistics in the new attachment order. Detaching every observer does not prevent the station from updating its own state.

The subject decides when to call `Notify`. This sample announces every valid reading, including repeated temperatures; change detection and initial-state replay are domain policies, not responsibilities of the base class.

## Behavior Notes

- Notification types must be non-null; reference and value types are supported. `Attach(null)`, `Detach(null)` and `Notify(null)` throw `ArgumentNullException`, including when there are no observers.
- `Attach` returns `true` for a new registration and `false` for the same observer instance already attached. Duplicate attachment does not change order. `Detach` returns `true` when it removes that exact instance, or `false` when absent. Overridden observer equality is ignored.
- Delivery is synchronous, in attachment order, using a snapshot captured when each `Notify` starts. Attaching or detaching inside a callback changes live registrations and `ObserverCount`, but not that snapshot. A removed observer still receives the current notification if its turn is reached; a new observer starts with the next notification.
- Detaching and reattaching moves the observer to the end of future delivery order. Nested notifications execute immediately with their own snapshots before the outer delivery resumes. Avoid notification feedback loops.
- Every callback receives the original notification, without copying. Use immutable notification objects when observers must see a stable value. The subject should finish updating its domain state before calling `Notify`.
- The first observer exception stops the remaining delivery and propagates unchanged. Earlier callback effects, domain state and subscription changes are not rolled back; a later notification can still be sent normally.
- Subjects strongly retain observers until detached or the subject becomes unreachable. They never own or dispose observers. Detach when a listener no longer needs notifications; one observer can subscribe to multiple independent subjects.
- Instances are not thread-safe. This is the classic Observer pattern, not the .NET reactive `System.IObserver<T>` / `System.IObservable<T>` protocol: there are no completion callbacks, error channels or disposable subscription tokens. Fully qualify `DesignPatterns.Behavioral.IObserver<T>` when `System.IObserver<T>` is also in scope.

## Run the Sample

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Observer example prints:

```text
-- Observe weather station changes --
Observers: 2
[Display] temperature: 20.0 C
[Statistics] readings: 1, average: 20.0 C
[Display] temperature: 22.0 C
[Statistics] readings: 2, average: 21.0 C
-- Detach the display --
Observers: 1
[Statistics] readings: 3, average: 22.0 C
-- Reattach without replaying prior readings --
Observers: 2
[Statistics] readings: 4, average: 23.0 C
[Display] temperature: 26.0 C
-- Detach all observers --
Observers: 0; station temperature: 28.0 C
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/Observer/) cover interface-based subscriptions, reference identity, ordering, null validation, repeated and value-type notifications, contravariant observers, independent subjects, snapshot changes, nested notifications and exception recovery.
