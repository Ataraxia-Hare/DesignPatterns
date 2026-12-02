# Facade Pattern

The Facade pattern gives clients a simple, higher-level interface to a subsystem of cooperating classes. A facade
coordinates the subsystem objects and hides their dependencies and order of use, while leaving those objects available
to clients that need more control. This sample includes [`Facade`](../../../DesignPatterns/Structural/Facade/Facade.cs),
a base class that lazily creates and shares subsystem objects and disposes the objects it owns when the facade is
disposed.

The implementation uses these roles:

| Role | Member | Description |
| --- | --- | --- |
| Facade | A class derived from `Facade` | Exposes domain operations and coordinates the subsystem objects needed for each operation. |
| Subsystem | A class or interface registered with `Register<TSubsystem>(...)` | Performs one part of the work. Its registration type is the exact key used by `Get<TSubsystem>()`. |
| Creator | `Register<TSubsystem>(() => ...)` | Describes how to create a subsystem object on its first request. The creator can call `Get<TSubsystem>()` to resolve dependencies. |
| Existing instance | `Register<TSubsystem>(instance)` | Supplies an already-created object that remains owned by the caller, not by the facade. |
| Resolver | `Get<TSubsystem>()` | Returns the same object on later requests and creates it only when first requested. |
| Lifecycle | `Dispose()` and `IsDisposed` | Disposes created objects in reverse creation order, while leaving registered instances untouched. |

## Home Theater

In [`FacadeSample.cs`](FacadeSample.cs), `HomeTheaterFacade` coordinates an amplifier, streaming player, projector, and
theater lights. Its public operations hide the steps involved in listening to music or watching a movie (abridged):

```csharp
private sealed class HomeTheaterFacade : Facade
{
    public HomeTheaterFacade()
    {
        Register<Amplifier>(() => new Amplifier());
        Register<StreamingPlayer>(() => new StreamingPlayer(Get<Amplifier>()));
        Register<Projector>(() => new Projector());
        Register<TheaterLights>(() => new TheaterLights());
    }

    public void ListenToMusic(string genre)
    {
        Get<StreamingPlayer>().PlayMusic(genre);
    }

    public void WatchMovie(string title)
    {
        Get<TheaterLights>().Dim();
        Get<Projector>().Show(title);
        Get<Amplifier>().SetVolume(8);
        Get<StreamingPlayer>().PlayMovie(title);
    }
}
```

The player creator obtains the amplifier through the facade, so requesting the player first creates the amplifier and
then the player. The projector and lights are not created until `WatchMovie` requests them. The facade turns these
several subsystem operations into a small interface for its client.

## Lazy Creation and Ownership

[`FacadeLifecycleSample.cs`](FacadeLifecycleSample.cs) registers a report query that depends on a database connection,
a mail client that is never requested, and a caller-owned audit log. The report query and database connection are
created only when the report runs. The facade disposes the query before the connection because the query depends on it;
it never creates the unused mail client and does not dispose the audit log.

```csharp
private sealed class ReportFacade : Facade
{
    public ReportFacade(AuditLog auditLog)
    {
        Register<DatabaseConnection>(() => new DatabaseConnection());
        Register<ReportQuery>(() => new ReportQuery(Get<DatabaseConnection>()));
        Register<MailClient>(() => new MailClient());
        Register(auditLog);
    }

    public void RunMonthlyReport()
    {
        Get<ReportQuery>().Run();
        Get<AuditLog>().Record("Monthly report completed.");
    }
}
```

## Behavior Notes

- Register creators in the derived facade's constructor. Specify the type argument explicitly when registering a
  creator or instance under an interface, for example `Register<IProjector>(() => new LaserProjector())`.
- Registrations are keyed by exact type. A registration for an interface is not found when requesting its concrete
  implementation type, or vice versa.
- Creators run lazily and at most once. They may request dependencies from the same facade, but a direct or indirect
  dependency cycle throws `InvalidOperationException`. Creator exceptions are propagated and can be retried on the
  next request.
- Creators run one at a time under a lock, so the facade can be used concurrently; a creator must not wait for another
  thread that uses the same facade. The subsystem objects themselves must be thread-safe when their operations are
  used concurrently.
- The facade owns objects returned by creators and disposes `IDisposable` objects in reverse creation order. Objects
  registered as existing instances remain caller-owned. Never dispose a facade while other threads are still using it.
- Disposing is idempotent and does not create unused subsystems. If one or more owned objects fail to dispose, the
  facade still attempts the rest and reports the failures in an `AggregateException`.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs the examples of each pattern in sequence. The Facade examples print:

```text
-- Home theater facade --
Amplifier created.
Streaming player created.
Amplifier is playing jazz music.
Theater lights created.
Theater lights dimmed.
Projector created.
Projector showing: The Grand Adventure.
Amplifier volume set to 8.
Playing movie: The Grand Adventure.
Streaming player stopped.
Projector turned off.
Theater lights brightened.
Amplifier turned off.
-- Report lifecycle facade --
Database connection opened.
Report query prepared.
Report: revenue increased by 8%.
Audit log: Monthly report completed.
Report query released.
Database connection closed.
Audit log still open after facade disposal: True
Cannot run a report after the facade is disposed.
Audit log closed by its owner.
```

The home theater facade creates the amplifier and player on the first request and creates the projector and lights only
when the movie starts. The lifecycle example shows dependency-aware disposal, an unused subsystem that is never created,
and an existing instance that remains open until its caller disposes it.
