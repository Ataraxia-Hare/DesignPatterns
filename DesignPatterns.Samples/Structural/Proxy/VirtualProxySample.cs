using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class VirtualProxySample
{
    private const int ThreadCount = 8;

    public static void Run()
    {
        var gallery = new[]
        {
            new ImageProxy("beach.png", 4000, 3000),
            new ImageProxy("forest.png", 6000, 4000),
            new ImageProxy("city.png", 8000, 6000)
        };

        Console.WriteLine("-- Lay out without loading --");
        foreach (IImage image in gallery)
        {
            Console.WriteLine($"{image.FileName}: {image.Width}x{image.Height}");
        }

        Console.WriteLine($"Images loaded: {HighResolutionImage.LoadCount}");

        Console.WriteLine("-- Load on first use --");
        var beach = gallery[0];
        Console.WriteLine($"{beach.FileName} loaded before Draw(): {beach.IsSubjectCreated}");
        Console.WriteLine(beach.Draw());
        Console.WriteLine(beach.Draw());
        Console.WriteLine($"{beach.FileName} loaded after Draw(): {beach.IsSubjectCreated}");
        Console.WriteLine($"Images loaded: {HighResolutionImage.LoadCount}");

        Console.WriteLine("-- Concurrent first use --");
        var forest = gallery[1];
        DrawConcurrently(forest);
        Console.WriteLine($"Threads drawing {forest.FileName} concurrently: {ThreadCount}");
        Console.WriteLine($"Images loaded: {HighResolutionImage.LoadCount}");
        var neverLoaded = gallery.Where(image => !image.IsSubjectCreated).Select(image => image.FileName);
        Console.WriteLine($"Never loaded: {string.Join(", ", neverLoaded)}");
    }

    private static void DrawConcurrently(IImage image)
    {
        using var startSignal = new Barrier(ThreadCount);

        var threads = Enumerable.Range(0, ThreadCount)
            .Select(_ => new Thread(() =>
            {
                // Release all threads at the same time so they race for the first use.
                startSignal.SignalAndWait();
                image.Draw();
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
    }

    private interface IImage
    {
        string FileName { get; }

        int Width { get; }

        int Height { get; }

        string Draw();
    }

    private sealed class HighResolutionImage : IImage
    {
        private static int _loadCount;

        public HighResolutionImage(string fileName, int width, int height)
        {
            Console.WriteLine($"Loading {fileName} from disk...");

            // Simulate an expensive load to widen the window in which threads compete for the first use.
            Thread.Sleep(100);
            Interlocked.Increment(ref _loadCount);

            FileName = fileName;
            Width = width;
            Height = height;
        }

        public static int LoadCount
        {
            get { return Volatile.Read(ref _loadCount); }
        }

        public string FileName { get; }

        public int Width { get; }

        public int Height { get; }

        public string Draw()
        {
            return $"Drawing {FileName} ({Width}x{Height})";
        }
    }

    // The proxy knows the metadata of the image up front, so only Draw() needs the loaded image.
    private sealed class ImageProxy : VirtualProxy<IImage>, IImage
    {
        public ImageProxy(string fileName, int width, int height)
        {
            FileName = fileName;
            Width = width;
            Height = height;
        }

        public string FileName { get; }

        public int Width { get; }

        public int Height { get; }

        public string Draw()
        {
            return Invoke(image => image.Draw());
        }

        protected override IImage CreateSubject()
        {
            return new HighResolutionImage(FileName, Width, Height);
        }
    }
}
