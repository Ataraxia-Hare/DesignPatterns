# LazySortList

Use [`LazySortList<T>`](../../../DesignPatterns/Collections/LazySortList.cs) to batch writes when you need ordered
reads but do not need to maintain order after every append. See the [tests](../../../DesignPatterns.Tests/Collections/LazySortListTests.cs).

```csharp
using System.Collections.Generic;
using DP.Collections;

var numbers = new LazySortList<int> { 3, 1 };
numbers.AddRange(new[] { 4, 2 }); // No comparisons yet. IsSorted is false.
var first = numbers[0];           // Sorts once and returns 1.
numbers.EnsureSorted();           // No additional comparisons.

numbers.Sort(Comparer<int>.Create((x, y) => y.CompareTo(x)));
numbers.Add(5);                   // Retains descending order for the next read.
foreach (var number in numbers)   // Sorts before enumeration: 5, 4, 3, 2, 1.
    System.Console.WriteLine(number);

var byLength = Comparer<string>.Create((x, y) => x.Length.CompareTo(y.Length));
var words = new LazySortList<string>(byLength) { "pear", "fig", "banana" };
var shortest = words[0];          // "fig"
```

## When the list sorts

The list implements both `IReadOnlyList<T>` and `ICollection<T>`. `CopyTo` copies in enumeration order.
All indices are sorted positions. Indexer reads **and writes**, `IndexOf`, `RemoveAt`, `GetEnumerator`, `CopyTo`, `Sort()`
and `EnsureSorted()` sort only when needed. A replacement or nonempty append marks the order unknown unless
at most one item remains. `Sort(comparer)` changes the retained ordering and applies it immediately; `null`
restores the default. Keep sort keys and comparer behavior fixed while items are stored.

`Count`, `Capacity`, `IsSorted`, `Contains`, `Remove` and `Clear` never sort. Removal preserves known order;
`Clear` resets it to sorted. Searches and removal by value use default equality, not ordering equivalence.
The in-place sort retains duplicates but is not stable. Failed sorts leave the order unknown without rollback.
The collection is not thread-safe, even for concurrent reads.
