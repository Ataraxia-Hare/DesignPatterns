# Bridge Pattern

The Bridge pattern decouples an abstraction from its implementation so that the two can vary independently. Both are separate class hierarchies: the abstraction, for example a remote control, defines the operations that clients use, and the implementation, for example the device it controls, is hidden behind an implementor interface that declares the primitive operations. The only link between them, the bridge, is the reference that the abstraction holds to an implementor. It can be useful when a feature would otherwise need one class for each combination of abstraction and implementation, when new abstractions and new implementations have to be added without changing each other, or when the implementation has to be chosen or exchanged at run time. However, it adds an interface and a level of indirection, so it only pays off when both sides really vary, and the implementor interface has to be designed with care: every implementor must provide all of its primitive operations, and every abstraction can only use what the interface offers.

This sample includes two implementations:

- [`Bridge<TImplementor>`](../../../DesignPatterns/Structural/Bridge/Bridge.cs): a base class for abstractions that hold the implementor passed to their constructor for their whole lifetime and expose it to the derived classes.
- [`SwitchableBridge<TImplementor>`](../../../DesignPatterns/Structural/Bridge/SwitchableBridge.cs): a thread-safe base class whose implementor can be exchanged at run time. An overridable hook runs before every switch and can reject it.

The implementations use these roles:

| Role | Member | Description |
| --- | --- | --- |
| Implementor | `TImplementor` | An interface (or abstract class) that declares the primitive operations. The abstraction depends only on it. |
| Concrete implementor | A class that implements `TImplementor` | Performs the primitive operations in one particular way. It knows nothing about the abstractions that use it. |
| Abstraction | A class derived from `Bridge<TImplementor>` or `SwitchableBridge<TImplementor>` | Defines the operations that clients use and implements them by calling the primitive operations of `Implementor`. |
| Refined abstraction | A class derived from the abstraction | Adds operations that are built from the same primitive operations and therefore work with every implementor. |
| Implementor reference | `Implementor` | A protected property of both base classes that returns the implementor. It is never `null`. |
| Switch | `SwitchImplementor(implementor)` | A protected method of `SwitchableBridge<TImplementor>` that replaces the implementor. Derived classes usually expose it under a domain-specific name. |
| Hook | `OnSwitching(oldImplementor, newImplementor)` | A protected virtual method of `SwitchableBridge<TImplementor>` that runs before a different implementor is published. It does nothing by default; throw from it to reject the switch. |

## Remote Controls and Devices

In [`BridgeSample.cs`](BridgeSample.cs), `RemoteControl` is the abstraction and `IDevice` is the implementor. `Tv` and `Radio` are concrete implementors, and `AdvancedRemoteControl` is a refined abstraction (abridged):

```csharp
private interface IDevice
{
    bool IsOn { get; }

    int Volume { get; }

    void PowerOn();

    void PowerOff();

    void SetVolume(int volume);
}

private class RemoteControl : Bridge<IDevice>
{
    public RemoteControl(IDevice device) : base(device)
    {
    }

    public void TogglePower()
    {
        var device = Implementor;
        if (device.IsOn)
        {
            device.PowerOff();
        }
        else
        {
            device.PowerOn();
        }
    }

    public void VolumeUp() => ChangeVolume(VolumeStep);

    public void VolumeDown() => ChangeVolume(-VolumeStep);

    private void ChangeVolume(int delta)
    {
        var device = Implementor;
        device.SetVolume(device.Volume + delta);
    }
}

private sealed class AdvancedRemoteControl : RemoteControl
{
    public void Mute()
    {
        var device = Implementor;
        if (_isMuted)
        {
            device.SetVolume(_volumeBeforeMute);
        }
        else
        {
            _volumeBeforeMute = device.Volume;
            device.SetVolume(0);
        }

        _isMuted = !_isMuted;
    }
}
```

The remote never mentions `Tv` or `Radio`; it only uses the primitive operations of `IDevice`. The client code takes a `RemoteControl` and cannot tell which device is behind it:

```csharp
private static void UseRemote(RemoteControl remote)
{
    remote.TogglePower();
    remote.VolumeUp();
    remote.VolumeUp();
    remote.VolumeUp();
    remote.VolumeDown();
}
```

The same calls give device-specific results because each device implements the primitive operations in its own way. The radio is quieter than the TV and limits its volume (abridged):

```csharp
private sealed class Radio : IDevice
{
    public void SetVolume(int volume)
    {
        Volume = Math.Clamp(volume, 0, MaxVolume);
        Console.WriteLine(volume > MaxVolume ? $"Radio: volume {Volume} (maximum)" : $"Radio: volume {Volume}");
    }
}
```

So the TV goes up to 50 and back to 40, while the third `VolumeUp()` on the radio stops at its maximum of 40 and `VolumeDown()` returns to 30. The remote does not need to know about this limit.

`AdvancedRemoteControl` adds `Mute()` using only `Volume` and `SetVolume`, so the feature works with every device, including a device that another remote has already used: it mutes and restores the volume that the first remote left, 40 for the TV and 30 for the radio. Both hierarchies can grow on their own. A new device needs one new implementor class and a new kind of remote needs one new abstraction class; every remote works with every device without a class for each combination.

## Switchable Logger

[`SwitchableBridgeSample.cs`](SwitchableBridgeSample.cs) shows a `Logger` whose sink can be exchanged while the application runs. `ILogSink` is the implementor, with `ConsoleSink`, `BufferedSink` and `CountingSink` as concrete implementors (abridged):

```csharp
private interface ILogSink
{
    string Name { get; }

    bool IsAvailable { get; }

    void Write(string line);

    void Flush();
}

private sealed class Logger : SwitchableBridge<ILogSink>
{
    public int MessageCount => Volatile.Read(ref _messageCount);

    public void Info(string message)
    {
        // Read the sink once so that the whole operation uses the same sink even if it is switched meanwhile.
        var sink = Implementor;
        var number = Interlocked.Increment(ref _messageCount);
        sink.Write($"#{number} {message}");
    }

    public void UseSink(ILogSink sink) => SwitchImplementor(sink);

    protected override void OnSwitching(ILogSink oldSink, ILogSink newSink)
    {
        if (!newSink.IsAvailable)
        {
            throw new InvalidOperationException($"The sink '{newSink.Name}' is not available.");
        }

        // The old sink is still the current one here, so it can hand over what it has buffered.
        oldSink.Flush();
    }
}
```

`UseSink` exposes `SwitchImplementor` under a name from the domain of the logger, so its clients never see the implementor type. Switching the sink neither recreates the logger nor resets its state: the messages are numbered from 1 to 5 across the console sink and the file sink. `BufferedSink` stands in for a file or a network connection and only keeps its lines until it is flushed, so nothing is printed for messages 3 and 4 until the logger goes back to the console. `OnSwitching` flushes the old sink while it is still the current one, which is why the two buffered lines appear before message 5.

When the new sink is not available, `OnSwitching` throws. The exception reaches the caller of `UseSink` and the logger keeps its current sink, so message 6 still goes to the console.

The last example uses a `Barrier` to start eight threads that log 500 messages each while a ninth thread switches between two `CountingSink` instances 50 times. Because `Info` reads the sink once, every message goes to exactly one of the two sinks, so the number of delivered messages always equals the number of logged messages. How the messages are distributed between the sinks varies between runs, so only the totals are printed.

## Behavior Notes

- The implementor is required: passing `null` to the constructor of either class throws an `ArgumentNullException`, so `Implementor` is never `null`.
- Neither class takes ownership of an implementor or disposes it. One implementor can be shared by several abstractions, as the TV is shared by `RemoteControl` and `AdvancedRemoteControl`, and the caller decides when it is released.
- `Bridge<TImplementor>` holds no mutable state, so `Implementor` can be read from several threads. Whether the operations of a derived class are thread-safe depends on the derived class and on the implementor.
- `SwitchableBridge<TImplementor>` reads `Implementor` without a lock and publishes a switch atomically, so every read returns either the previous or the new implementor. An operation that needs the implementor more than once should read it once into a local variable, as `Logger.Info` does, otherwise a switch in between makes it use two different implementors.
- An operation that has already read the previous implementor keeps using it after a switch. The previous implementor can therefore still receive calls after `OnSwitching` has returned, and releasing it is up to the caller, who knows when it is no longer in use.
- Switches are serialized by a lock, so `OnSwitching` never runs concurrently and the transitions of concurrent switches form a chain in which the new implementor of one switch is the previous implementor of the next. A slow `OnSwitching` delays other switches but not the reads of `Implementor`.
- `OnSwitching` runs while the lock is held. It must not wait for another thread that switches the implementor, and calling `SwitchImplementor` from it throws an `InvalidOperationException`.
- `OnSwitching` runs before the new implementor is published, so `Implementor` still returns the old one while it runs. It is called only for a real switch: not for the implementor passed to the constructor and not when `SwitchImplementor` is called with the current implementor. A `null` argument is rejected with an `ArgumentNullException` before the hook runs.
- If `OnSwitching` throws, the exception is propagated to the caller of `SwitchImplementor`, the current implementor stays in place and later switches work normally.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Bridge examples print:

```text
-- One remote, different devices --
TV: power on
TV: volume 30
TV: volume 40
TV: volume 50
TV: volume 40
Radio: power on
Radio: volume 30
Radio: volume 40
Radio: volume 40 (maximum)
Radio: volume 30
-- A refined remote, the same devices --
TV: volume 0
TV: volume 40
Radio: volume 0
Radio: volume 30
Devices now: TV at volume 40, radio at volume 30
-- Switch the sink at run time --
[console] #1 Application started
[console] #2 Loading configuration
Lines waiting in the file sink: 2
[file] #3 Configuration loaded
[file] #4 Listening on port 8080
[console] #5 Back on the console
Messages logged: 5
-- Reject a sink that is not available --
Caught: The sink 'remote' is not available.
[console] #6 Still using the console sink
-- Switch while several threads are logging --
Messages logged: 4000
Messages delivered: 4000
```

The same remote operations produce device-specific results, and the refined remote works with both devices without knowing either of them. The logger keeps numbering its messages while its sink changes, flushes the old sink before the new one takes over, rejects a sink that is not available without losing the current one, and loses no message when the sink is switched while several threads are logging.
