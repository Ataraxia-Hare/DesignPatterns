# Pooled Array

[`PooledArray<T>`](../../../DesignPatterns/Pool/Buffers/PooledArray.cs) owns a contiguous rental until resized or disposed.
Use `Clear()` to reuse capacity and `TrimExcess()` to release excess storage. Pooling can reduce allocations but
does not eliminate them. Do not share an instance across threads or keep spans or element references across mutations.

```csharp
using System;
using DP.Pool;

using var values = new PooledArray<int>(capacity: 32, clearArray: true);
values.Add(42);
values.Span[0]++;
Console.WriteLine(values.Pop()); // 43
```
