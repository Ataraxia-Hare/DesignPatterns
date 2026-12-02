# Flyweight Pattern

The Flyweight pattern reduces memory use by sharing objects that contain intrinsic state, the data common to many uses. Each client keeps its extrinsic state, the data that varies from use to use, and supplies it to the flyweight when needed. A forest can share one tree kind across thousands of trees while each tree keeps its own coordinates. However, sharing is useful only when the common state is substantial and can be separated cleanly from client-specific state.

This sample includes two implementations:

- [`FlyweightFactory<TKey, TFlyweight>`](../../../DesignPatterns/Structural/Flyweight/FlyweightFactory.cs): a thread-safe factory that strongly holds one lazily created flyweight for each key until it is removed.
- [`WeakFlyweightFactory<TKey, TFlyweight>`](../../../DesignPatterns/Structural/Flyweight/WeakFlyweightFactory.cs): a thread-safe factory that weakly references flyweights, allowing the garbage collector to reclaim them when no client uses them.

The Flyweight pattern uses the following roles. The Flyweight and Client are application-specific types; the library provides the factory interface and its two pooling policies.

| Role | Member | Description |
| --- | --- | --- |
| Flyweight | `ITreeKind`, `IGlyph` | Defines operations that accept extrinsic state rather than storing it. |
| Concrete flyweight | `TreeKind`, `Glyph` | Stores the intrinsic state shared by all clients of an equal key. |
| Flyweight factory | `IFlyweightFactory<TKey, TFlyweight>` | Lets clients request a shared flyweight without depending on a concrete pool. |
| Strong pool | `FlyweightFactory<TKey, TFlyweight>` | Retains each created flyweight until `Remove` or `Clear`. |
| Weak pool | `WeakFlyweightFactory<TKey, TFlyweight>` | Retains only weak references and can purge entries whose flyweights were collected. |
| Client | `Tree`, `TextLine` | Stores extrinsic state and uses a factory to obtain shared flyweights. |

## Sharing Tree Kinds

[`FlyweightFactorySample.cs`](FlyweightFactorySample.cs) plants 1,000 trees concurrently. Each tree keeps its own coordinates, while a value-equality tuple identifies the tree kind and its intrinsic color and texture:

```csharp
var factory = new FlyweightFactory<(string Name, string Color, string Texture), ITreeKind>(
    key => new TreeKind(key.Name, key.Color, key.Texture));

Parallel.For(0, trees.Length, index =>
{
    var kind = kinds[index % kinds.Length];
    trees[index] = new Tree(index % 100, index / 100, factory.GetFlyweight(kind));
});
```

The sample creates only three `TreeKind` instances for the 1,000 trees. `TreeKind.RenderAt(x, y)` receives the coordinates from each client instead of storing them in the shared flyweight.

## Reclaiming Unused Glyphs

[`WeakFlyweightFactorySample.cs`](WeakFlyweightFactorySample.cs) renders the text `hello`. The five character positions share four glyph flyweights because the two `l` characters have the same key. The text line is then released; after collection, the weak pool reports no live glyphs and creates them again when another line is rendered.

```csharp
var factory = new WeakFlyweightFactory<char, IGlyph>(symbol => new Glyph(symbol));
var glyph = factory.GetFlyweight('l');
var sameGlyph = factory.GetFlyweight('l');

Console.WriteLine(ReferenceEquals(glyph, sameGlyph));
```

A weak pool does not keep a glyph alive by itself. A flyweight remains shared while any client holds a strong reference to it; once all clients release it, the garbage collector may reclaim it.

## Behavior Notes

- Both factories are thread-safe. Concurrent first requests for the same key share one creation at a time; requests for different keys can proceed concurrently. Flyweights themselves should be immutable or otherwise thread-safe because clients share them.
- `IFlyweightFactory<in TKey, out TFlyweight>` is contravariant in its key type and covariant in its flyweight type, so clients can depend on a factory interface rather than a concrete factory.
- Keys use `EqualityComparer<TKey>.Default` unless a comparer is provided. Use immutable value-equality keys, such as a `ValueTuple` or a custom struct, when intrinsic state has multiple parts.
- `FlyweightFactory<TKey, TFlyweight>` retains strong references until `Remove(key)` or `Clear()` removes a completed entry. A failed creator is not cached, so a later request retries it. The factory never disposes flyweights; clients that already received an instance can continue using it after its entry is removed.
- `WeakFlyweightFactory<TKey, TFlyweight>` reports only live flyweights in `Count`, `Keys`, `Contains` and `TryGetFlyweight`. `Purge()` removes entries whose targets have already been collected; it does not force collection. New entries also trigger amortized automatic cleanup, so dead map entries do not accumulate indefinitely.
- Garbage collection timing is non-deterministic. `Remove` and `Clear` change the pool mapping but do not invalidate or dispose flyweights already returned to clients. A later request can create a different instance.
- A creator may request a different key from the same factory. Requesting its own key throws `InvalidOperationException`; creators on different threads that wait for each other's keys can deadlock.

## Run the Sample

From the repository root, run:

```sh
dotnet run --project DesignPatterns.Samples
```

The Flyweight examples print:

```text
Flyweight pattern with a strong pool:
Trees planted: 1000
Tree kinds created: 3
green oak with rough bark at (0, 0)
green oak with rough bark at (3, 0)
Same oak flyweight: True
Flyweight pattern with a weak pool:
Rendered line: h@0 e@1 l@2 l@3 o@4
Live glyphs: 4
Line collected: True
Live glyphs after collection: 0
Rendered line: h@0 e@1 l@2 l@3 o@4
Live glyphs: 4
Glyphs created after rendering twice: 8
```
