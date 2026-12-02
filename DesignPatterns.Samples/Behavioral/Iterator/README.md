# Iterator Pattern

The Iterator pattern separates traversal from a collection's representation. A client advances a cursor through a common contract without knowing whether the elements live in a list, a tree or another structure. Each traversal has its own cursor.

This implementation uses the standard `IEnumerable<T>` and `IEnumerator<T>` contracts instead of introducing parallel interfaces, so it works with `foreach`, LINQ and non-generic enumeration.

- [`Aggregate<T>`](../../../DesignPatterns/Behavioral/Iterator/Aggregate.cs) delegates enumeration to `CreateIterator()`. Concrete aggregates must create a fresh, non-null iterator for each call.
- [`Iterator<T>`](../../../DesignPatterns/Behavioral/Iterator/Iterator.cs) manages current-element validity, completion, resetting and disposal. Derived iterators implement `MoveNextCore(out T current)`.
- [`ReadOnlyListIterator<T>`](../../../DesignPatterns/Behavioral/Iterator/ReadOnlyListIterator.cs) provides forward or reverse traversal over an `IReadOnlyList<T>` with at most one index lookup per move and constant additional space. Move cost depends on the source's count and indexer implementations.

| Role | Sample member | Description |
| --- | --- | --- |
| Aggregate contract | `IEnumerable<T>` | Lets consumers request independent traversals. |
| Iterator contract | `IEnumerator<T>` | Exposes `MoveNext()`, `Current`, `Reset()` and `Dispose()`. |
| Concrete aggregate | `Playlist`, `Tree` | Hides storage and chooses the default traversal algorithm. |
| Concrete iterator | `ReadOnlyListIterator<T>`, `DepthFirstIterator` | Holds traversal state separately from the aggregate. |
| Client | `Run()` | Visits elements without indexing the collection or walking its children. |

## Playlist: Forward, Reverse and Independent Cursors

[`IteratorSample.cs`](IteratorSample.cs) implements a playlist as an aggregate:

```csharp
private sealed class Playlist : Aggregate<string>
{
    private readonly IReadOnlyList<string> _tracks;

    public Playlist(params string[] tracks)
    {
        _tracks = tracks;
    }

    public override IEnumerator<string> CreateIterator() =>
        new ReadOnlyListIterator<string>(_tracks);

    public IEnumerator<string> CreateReverseIterator() =>
        new ReadOnlyListIterator<string>(_tracks, reverse: true);
}
```

`foreach` uses the default forward iterator. An explicit reverse iterator traverses the same tracks without changing their storage order. Interleaving two cursors does not change either cursor's position, and resetting one cursor does not affect the other.

## Tree: A Different Traversal Algorithm

[`TreeIteratorSample.cs`](TreeIteratorSample.cs) uses the same contracts to traverse an acyclic tree in depth-first pre-order, including the root. `DepthFirstIterator` derives from `Iterator<TreeNode>` and maintains its own stack of pending nodes instead of an index. Children are pushed in reverse order so they are visited in their original order, without recursive calls.

The reset hook rebuilds the pending stack. The disposal hook clears it, including when a consumer stops early. Neither hook modifies or disposes tree nodes. Shared nodes would be visited once per path; the sample assumes no cycles or concurrent tree mutations. The library's existing Composite traversal helpers remain independent of this example.

## Cursor Contract

- A new or successfully reset cursor is positioned before the first element. Call `MoveNext()` before reading `Current`. A successful move makes `Current` available without advancing again, including when the element is `null`, a duplicate or a default value.
- Before the first successful move, after completion, or after a failed move, reading `Current` throws `InvalidOperationException`. Generic and non-generic current properties behave consistently.
- Once a move returns `false`, subsequent moves return `false` without calling the traversal hook. A successful reset starts a new traversal.
- `Iterator<T>.ResetCore()` throws `NotSupportedException` by default. `ReadOnlyListIterator<T>` and the sample tree iterator support resetting. A failed reset leaves base cursor state unchanged; a derived hook must preserve its own state on failure.
- `Dispose()` invalidates the cursor and calls the disposal hook once. Later disposals do nothing; `Current`, `MoveNext()` and `Reset()` then throw `ObjectDisposedException`, even if cleanup failed. Completion alone does not dispose a cursor: use `using` for explicit iteration; `foreach` disposes automatically on completion, early exit or an exception.
- Hook exceptions propagate unchanged. A failed move invalidates the previous current element; the base class cannot roll back partial effects inside a custom hook. Retrying is safe only when that algorithm supports it.
- `ReadOnlyListIterator<T>` rejects a null source immediately. It retains the supplied list without copying it, and owns neither the list nor its elements. Do not modify the underlying list during traversal: `IReadOnlyList<T>` does not guarantee immutability or fail-fast mutation detection. Changes between completed traversals become visible after reset.
- Iterators are not thread-safe, and their hooks must not reenter the same cursor. Aggregate implementations define their own storage and concurrency policies.

## Run the Samples

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Iterator examples print:

```text
-- Traverse a playlist without exposing its storage --
Track: Intro
Track: Northern Lights
Track: Finale
-- Reverse the traversal with another iterator --
Reverse: Finale
Reverse: Northern Lights
Reverse: Intro
-- Interleave independent playlist cursors --
First cursor: Northern Lights
Second cursor: Intro
-- Reset and replay a cursor --
After reset: Intro
-- Use the same iterator contract for a tree --
Node: Release
Node: Design
Node: API
Node: Storage
Node: Build
Node: Test
-- Stop a traversal early and dispose its cursor --
Found: Storage
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/Iterator/) cover forward and reverse order, empty and singleton lists, nullable and repeated elements, independent cursors, reset and completion, disposal, exception recovery, and generic, non-generic and LINQ consumers.
