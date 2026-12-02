using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class SwitchableBridgeSample
{
    private const int WriterCount = 8;
    private const int MessagesPerWriter = 500;
    private const int SwitchCount = 50;

    public static void Run()
    {
        var console = new ConsoleSink();
        var file = new BufferedSink("file");
        var logger = new Logger(console);

        Console.WriteLine("-- Switch the sink at run time --");
        logger.Info("Application started");
        logger.Info("Loading configuration");

        logger.UseSink(file);
        logger.Info("Configuration loaded");
        logger.Info("Listening on port 8080");
        Console.WriteLine($"Lines waiting in the file sink: {file.BufferedCount}");

        logger.UseSink(console);
        logger.Info("Back on the console");
        Console.WriteLine($"Messages logged: {logger.MessageCount}");

        Console.WriteLine("-- Reject a sink that is not available --");
        try
        {
            logger.UseSink(new BufferedSink("remote", isAvailable: false));
        }
        catch (InvalidOperationException exception)
        {
            Console.WriteLine($"Caught: {exception.Message}");
        }

        logger.Info("Still using the console sink");

        Console.WriteLine("-- Switch while several threads are logging --");
        LogWhileSwitching();
    }

    private static void LogWhileSwitching()
    {
        var first = new CountingSink();
        var second = new CountingSink();
        var logger = new Logger(first);
        using var startSignal = new Barrier(WriterCount + 1);

        var threads = new List<Thread>();
        for (var writer = 0; writer < WriterCount; writer++)
        {
            threads.Add(new Thread(() =>
            {
                // Release all threads at the same time so the sink is switched while the writers are logging.
                startSignal.SignalAndWait();
                for (var i = 0; i < MessagesPerWriter; i++)
                {
                    logger.Info("Working");
                }
            }));
        }

        threads.Add(new Thread(() =>
        {
            startSignal.SignalAndWait();
            for (var i = 0; i < SwitchCount; i++)
            {
                logger.UseSink(i % 2 == 0 ? second : first);
            }
        }));

        foreach (var thread in threads)
        {
            thread.Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Console.WriteLine($"Messages logged: {logger.MessageCount}");
        Console.WriteLine($"Messages delivered: {first.Count + second.Count}");
    }

    // The implementor: where the lines of a logger end up.
    private interface ILogSink
    {
        string Name { get; }

        bool IsAvailable { get; }

        void Write(string line);

        void Flush();
    }

    private sealed class ConsoleSink : ILogSink
    {
        public string Name
        {
            get { return "console"; }
        }

        public bool IsAvailable
        {
            get { return true; }
        }

        public void Write(string line)
        {
            Console.WriteLine($"[console] {line}");
        }

        public void Flush()
        {
        }
    }

    // Stands in for a file or a network connection: it keeps the lines until it is flushed.
    private sealed class BufferedSink : ILogSink
    {
        private readonly List<string> _lines = new();

        public BufferedSink(string name, bool isAvailable = true)
        {
            Name = name;
            IsAvailable = isAvailable;
        }

        public int BufferedCount
        {
            get { return _lines.Count; }
        }

        public string Name { get; }

        public bool IsAvailable { get; }

        public void Write(string line)
        {
            _lines.Add(line);
        }

        public void Flush()
        {
            foreach (var line in _lines)
            {
                Console.WriteLine($"[{Name}] {line}");
            }

            _lines.Clear();
        }
    }

    private sealed class CountingSink : ILogSink
    {
        private int _count;

        public int Count
        {
            get { return Volatile.Read(ref _count); }
        }

        public string Name
        {
            get { return "counter"; }
        }

        public bool IsAvailable
        {
            get { return true; }
        }

        public void Write(string line)
        {
            Interlocked.Increment(ref _count);
        }

        public void Flush()
        {
        }
    }

    // The abstraction: a logger that sends its messages to the current sink. Switching the sink neither recreates the
    // logger nor resets its message counter.
    private sealed class Logger : SwitchableBridge<ILogSink>
    {
        private int _messageCount;

        public Logger(ILogSink sink) : base(sink)
        {
        }

        public int MessageCount
        {
            get { return Volatile.Read(ref _messageCount); }
        }

        public void Info(string message)
        {
            // Read the sink once so that the whole operation uses the same sink even if it is switched meanwhile.
            var sink = Implementor;
            var number = Interlocked.Increment(ref _messageCount);
            sink.Write($"#{number} {message}");
        }

        public void UseSink(ILogSink sink)
        {
            SwitchImplementor(sink);
        }

        protected override void OnSwitching(ILogSink oldSink, ILogSink newSink)
        {
            if (!newSink.IsAvailable)
            {
                throw new InvalidOperationException($"The sink '{newSink.Name}' is not available.");
            }

            // The old sink is still the current one here, so it can hand over what it has buffered.
            oldSink.Flush();
        }
    }
}
