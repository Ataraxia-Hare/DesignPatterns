using BenchmarkDotNet.Attributes;
using DesignPatterns.Pool.Collections;

namespace DesignPatterns.Benchmarks;

[MemoryDiagnoser]
public class CollectionsPoolBenchmarks
{
    private const int Size = 128;

    [Params(false, true)]
    public bool Pooled { get; set; }

    [Benchmark]
    public int List()
    {
        var list = Pooled ? CollectionsPool.RentList<int>(Size) : new List<int>(Size);
        for (var i = 0; i < Size; i++)
        {
            list.Add(i);
        }

        var result = list[Size - 1];
        if (Pooled)
        {
            CollectionsPool.Return(list);
        }

        return result;
    }

    [Benchmark]
    public int HashSet()
    {
        var set = Pooled ? CollectionsPool.RentHashSet<int>(Size) : new HashSet<int>(Size);
        for (var i = 0; i < Size; i++)
        {
            set.Add(i);
        }

        var result = set.Count;
        if (Pooled)
        {
            CollectionsPool.Return(set);
        }

        return result;
    }

    [Benchmark]
    public int Dictionary()
    {
        var map = Pooled ? CollectionsPool.RentDictionary<int, int>(Size) : new Dictionary<int, int>(Size);
        for (var i = 0; i < Size; i++)
        {
            map.Add(i, i);
        }

        var result = map[Size - 1];
        if (Pooled)
        {
            CollectionsPool.Return(map);
        }

        return result;
    }

    [Benchmark]
    public int Queue()
    {
        var queue = Pooled ? CollectionsPool.RentQueue<int>(Size) : new Queue<int>(Size);
        for (var i = 0; i < Size; i++)
        {
            queue.Enqueue(i);
        }

        var result = queue.Peek();
        if (Pooled)
        {
            CollectionsPool.Return(queue);
        }

        return result;
    }

    [Benchmark]
    public int Stack()
    {
        var stack = Pooled ? CollectionsPool.RentStack<int>(Size) : new Stack<int>(Size);
        for (var i = 0; i < Size; i++)
        {
            stack.Push(i);
        }

        var result = stack.Peek();
        if (Pooled)
        {
            CollectionsPool.Return(stack);
        }

        return result;
    }

    [Benchmark]
    public int LinkedList()
    {
        var list = Pooled ? CollectionsPool.RentLinkedList<int>(Size) : new LinkedList<int>();
        for (var i = 0; i < Size; i++)
        {
            list.AddLast(i);
        }

        var result = list.Last!.Value;
        if (Pooled)
        {
            CollectionsPool.Return(list);
        }

        return result;
    }
}
