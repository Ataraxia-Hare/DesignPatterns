# DefaultHandle

Derive from [`DefaultHandle<THandle, TDefault>`](../../../DesignPatterns/Containers/DefaultHandle.cs) to let callers
replace a reference temporarily without losing the original default instance.

```csharp
using System;
using System.Collections.Generic;
using DP.Containers;

var items = new ItemHandle();
items.Handle.Add("original");
items.Handle = new List<string> { "temporary" };
Console.WriteLine(items.IsDefault); // False
items.Reset();
Console.WriteLine(items.Handle[0]); // original

sealed class ItemHandle : DefaultHandle<IList<string>, List<string>> { }
```

`TDefault` must implement or derive from `THandle` and have a public parameterless constructor.
Each container creates its `Default` once. `Reset()` and assigning `null` to `Handle` both restore that
same instance, including any changes made to it. `IsDefault` checks reference identity, not value equality.
Instances are not thread-safe.
