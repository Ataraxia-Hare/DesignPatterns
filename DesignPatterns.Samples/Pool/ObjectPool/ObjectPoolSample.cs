using System.Text;
using DesignPatterns.Pool;

namespace DesignPatterns.Samples.Pool;

/// <summary>Shows how to reuse text buffers and request state.</summary>
internal static class ObjectPoolSample
{
    /// <summary>Runs both pooling examples.</summary>
    public static void Run()
    {
        var pool = new ObjectPool<StringBuilder>(
            factory: static () => new StringBuilder(),
            reset: static builder => builder.Clear(),
            maxCapacity: 100);

        StringBuilder builder = pool.Get();
        builder.Append("Hello World");
        pool.Release(builder);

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

        var next = requests.Get();
        Console.WriteLine($"Headers after request reset: {next.Headers.Count}");
        requests.Release(next);
    }

    private sealed class Request
    {
        public Dictionary<string, string> Headers { get; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
