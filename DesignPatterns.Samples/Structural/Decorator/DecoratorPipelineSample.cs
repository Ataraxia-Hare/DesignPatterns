using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class DecoratorPipelineSample
{
    public static void Run()
    {
        var pipeline = CreatePipeline("slack, sms");

        Console.WriteLine("-- Stack the decorators of a configuration --");
        var alerts = pipeline.Apply(new EmailNotifier("ops@example.com"));
        Console.WriteLine($"Layers: {Describe(alerts)}");
        alerts.Send("Disk is almost full.");

        Console.WriteLine("-- The first decorator added is the outermost --");
        var reversed = CreatePipeline("sms, slack").Apply(new EmailNotifier("ops@example.com"));
        Console.WriteLine($"Layers: {Describe(reversed)}");
        reversed.Send("Disk is almost full.");

        Console.WriteLine("-- Reuse the pipeline for another component --");
        var devAlerts = pipeline.Apply(new EmailNotifier("dev@example.com"));
        devAlerts.Send("Build failed.");
        var sharedLayers = Decorator<INotifier>.GetLayers(alerts).Intersect(Decorator<INotifier>.GetLayers(devAlerts));
        Console.WriteLine($"The two stacks share a layer: {sharedLayers.Any()}");

        Console.WriteLine("-- Configure no decorators --");
        var email = new EmailNotifier("ops@example.com");
        var undecorated = CreatePipeline(string.Empty).Apply(email);
        undecorated.Send("Disk is almost full.");
        Console.WriteLine($"The component is returned as it is: {ReferenceEquals(undecorated, email)}");
    }

    // Every channel name adds a factory; the order of the names is the order of the layers, outermost first.
    private static DecoratorPipeline<INotifier> CreatePipeline(string channels)
    {
        var pipeline = new DecoratorPipeline<INotifier>();
        var options = StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries;

        foreach (var channel in channels.Split(',', options))
        {
            switch (channel)
            {
                case "slack":
                    pipeline.Add(notifier => new SlackNotifier(notifier, "#alerts"));
                    break;
                case "sms":
                    pipeline.Add(notifier => new SmsNotifier(notifier, "+1 555 0100"));
                    break;
                default:
                    throw new ArgumentException($"Unknown channel '{channel}'.", nameof(channels));
            }
        }

        return pipeline;
    }

    private static string Describe(INotifier notifier)
    {
        return string.Join(" -> ", Decorator<INotifier>.GetLayers(notifier).Select(layer => layer.GetType().Name));
    }

    private interface INotifier
    {
        void Send(string message);
    }

    private sealed class EmailNotifier : INotifier
    {
        private readonly string _address;

        public EmailNotifier(string address)
        {
            _address = address;
        }

        public void Send(string message)
        {
            Console.WriteLine($"[email {_address}] {message}");
        }
    }

    private sealed class SmsNotifier : Decorator<INotifier>, INotifier
    {
        private readonly string _number;

        public SmsNotifier(INotifier notifier, string number) : base(notifier)
        {
            _number = number;
        }

        public void Send(string message)
        {
            Console.WriteLine($"[sms {_number}] {message}");
            Component.Send(message);
        }
    }

    private sealed class SlackNotifier : Decorator<INotifier>, INotifier
    {
        private readonly string _channel;

        public SlackNotifier(INotifier notifier, string channel) : base(notifier)
        {
            _channel = channel;
        }

        public void Send(string message)
        {
            Console.WriteLine($"[slack {_channel}] {message}");
            Component.Send(message);
        }
    }
}
