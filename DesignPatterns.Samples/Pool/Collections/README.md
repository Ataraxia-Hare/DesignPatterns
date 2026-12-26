# Collection Pools

[`CollectionsPool`](../../../DesignPatterns/Pool/Collections/CollectionsPool.cs) rents empty lists, sets, dictionaries,
queues, stacks and linked lists. Each closed type has an independent, synchronized pool. The collection itself
belongs to one caller; return it exactly once and never use it afterwards. A duplicate still cached is ignored,
but a stale reference cannot be distinguished from a fresh rental.

```csharp
using DP.Pool;

// Optional startup configuration; changing it drops cached entries and resets this pool's counters.
ListPool<int>.Configure(new CollectionPoolOptions(maxRetainedPerBucket: 4,
    maxRetainedCapacity: 4096, maxRetainedTotal: 32));
var values = CollectionsPool.RentList<int>(128);
try
{
    values.Add(42);
}
finally
{
    CollectionsPool.Return(values);
}
var snapshot = ListPool<int>.Statistics;
```

## Buckets and retention

The limits shown are the defaults. A size hint selects the first available matching or larger bucket,
not a guaranteed minimum capacity. Sizes round up to powers of two (0 shares 1). Lists use capacity;
other types use the count before clearing. Linked lists reuse only the list, not its nodes. Returns clear
even rejected collections. Custom comparers and derived types are not cached.

On .NET 8 the limit also checks actual buffer capacity. On .NET Standard 2.0 sets, dictionaries, queues
and stacks have no public capacity query, so the limit applies to count and these pools use weak references.
GC may reclaim even small entries. Statistics are consistent snapshots per pool; discarded entries include
rejected returns and observed expired references.

## Benchmarks

Run the [benchmarks](../../../DesignPatterns.Benchmarks/CollectionsPoolBenchmarks.cs) from the repository root:

```sh
dotnet run --project DesignPatterns.Benchmarks -c Release -- --filter "*CollectionsPool*" --job short --iterationTime 150
```

Each operation writes 128 integers, including return and cleanup for pooled collections.
