using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class ThreadSafeSingletonSample
{
    private const int ThreadCount = 8;

    public static void Run()
    {
        Console.WriteLine($"Instance created before first access: {CaseThreadSafeSingleton.IsInstanceCreated}");

        var instances = new CaseThreadSafeSingleton[ThreadCount];
        using var startSignal = new Barrier(ThreadCount);

        var threads = Enumerable.Range(0, ThreadCount)
            .Select(index => new Thread(() =>
            {
                // Release all threads at the same time so they race for the first access.
                startSignal.SignalAndWait();
                instances[index] = CaseThreadSafeSingleton.Instance;
            }))
            .ToArray();

        foreach (var thread in threads)
        {
            thread.Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Console.WriteLine($"Instance created after first access: {CaseThreadSafeSingleton.IsInstanceCreated}");
        Console.WriteLine($"Threads accessing Instance concurrently: {ThreadCount}");
        Console.WriteLine($"Distinct instances observed: {instances.Distinct().Count()}");
        Console.WriteLine($"Constructor calls: {CaseThreadSafeSingleton.ConstructorCalls}");

        Console.WriteLine(CaseThreadSafeSingleton.Instance.ToString());
        CaseThreadSafeSingleton.Instance.DoSomething();
    }

    private sealed class CaseThreadSafeSingleton : ThreadSafeSingleton<CaseThreadSafeSingleton>
    {
        private static int _constructorCalls;

        public CaseThreadSafeSingleton()
        {
            Interlocked.Increment(ref _constructorCalls);

            // Simulate an expensive construction to widen the window in which threads compete for the first access.
            Thread.Sleep(100);
        }

        public static int ConstructorCalls
        {
            get { return Volatile.Read(ref _constructorCalls); }
        }

        protected override void OnCreate()
        {
            Console.WriteLine(
                $"CaseThreadSafeSingleton instance created on thread {Environment.CurrentManagedThreadId}.");
        }

        public override string ToString()
        {
            return "CaseThreadSafeSingleton instance";
        }

        public void DoSomething()
        {
            Console.WriteLine("Doing something in CaseThreadSafeSingleton.");
        }
    }
}
