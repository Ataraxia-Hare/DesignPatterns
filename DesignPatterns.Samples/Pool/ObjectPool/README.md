# Object Pool

`DesignPatterns.Pool.ObjectPool<T>` caches up to `MaxCapacity` idle items (default 32).
It does not limit concurrent borrowers. `Count` is a snapshot, not a reservation.

```csharp
using System.Text;
using DesignPatterns.Pool;

var pool = new ObjectPool<StringBuilder>(
    factory: static () => new StringBuilder(),
    reset: static builder => builder.Clear(),
    maxCapacity: 100);

StringBuilder builder = pool.Get();
builder.Append("Hello World");
pool.Release(builder);
```

The sample uses C# 9 static lambdas. For C# 8, omit `static`.

## Custom request state

[ObjectPoolSample.cs](ObjectPoolSample.cs) creates a request with a case-insensitive header
dictionary on each cache miss. The reset clears the headers but keeps the allocated dictionary.

```csharp
var requests = new ObjectPool<Request>(
    factory: static () => new Request(),
    reset: static request =>
    {
        request.Headers.Clear();
        return request;
    });

var request = requests.Get();
try
{
    request.Headers.Add("Accept", "application/json");
}
finally
{
    requests.Release(request);
}
```

Return each borrow at most once and stop using it before calling `Release`. The pool does
not track ownership or detect duplicate returns. The factory must create a fresh item.
Reset is a `Func<T, T>`: return the original reference after mutation, a replacement
that is not shared, or a new value for a value type. Null inputs and results are rejected.

Callbacks can run concurrently. Exceptions propagate; a failed reset leaves the item with
the caller. Even a full or zero-capacity pool runs reset before dropping an item.
`Clear()` drops idle items without disposal and invalidates pending returns, even if
their reset finishes later. Outstanding borrows can still be returned after the clear.

## One static pool per type

[PooledObjectSample.cs](PooledObjectSample.cs) derives `DamageInfo` from
`PooledObject<DamageInfo>` and overrides `Reset()` to clear both event fields.
Use `Rent()` and return the instance in `finally` after the last consumer finishes.
`Return(null)` does nothing. Never use a returned instance or return it twice.

Each closed type gets its own lazy pool with the default 32 idle slots.
`DamageInfo.Clear()` affects only that pool, with the same pending-return rules as above.
Pool operations are thread-safe; the event itself is not synchronized.
Use `ObjectPool<T>` directly for custom capacity or a separate pool per consumer.
