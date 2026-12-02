using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class AdapterRegistrySample
{
    private const int ThreadCount = 8;

    public static void Run()
    {
        // The registry picks the adapter by the type of the object, so supporting one more library needs one registration.
        var notifiers = new AdapterRegistry<INotifier>();
        notifiers.Register<MailClient>(client => new MailNotifier(client, "ops@example.com"));
        notifiers.Register<SmsGateway>(gateway => new SmsNotifier(gateway, "+1-555-0100"));
        notifiers.Register<ChatBot>(bot => new ChatNotifier(bot, "#alerts"));

        ShowAdaptedObjects(notifiers);
        ShowDerivedClass(notifiers);
        ShowObjectWithoutAdapter(notifiers);
        ShowChangedRegistrations(notifiers);
        ShowNativeImplementation(notifiers);
        ShowConcurrentAdaptation(notifiers);
    }

    private static void ShowAdaptedObjects(AdapterRegistry<INotifier> notifiers)
    {
        Console.WriteLine("-- Adapt by the type of the object --");
        Console.WriteLine($"Registered adapters: {notifiers.Count}");

        // The caller only knows that the objects come from different libraries and that it needs an INotifier.
        var channels = new object[] { new MailClient(), new SmsGateway(), new ChatBot() };
        foreach (var channel in channels)
        {
            notifiers.Adapt(channel).Send("Deployment finished");
        }
    }

    private static void ShowDerivedClass(AdapterRegistry<INotifier> notifiers)
    {
        Console.WriteLine("-- Use the registration of a base class --");

        // AuditedMailClient has no registration of its own, so the one for its base class MailClient applies.
        var adapter = notifiers.Adapt(new AuditedMailClient());

        Console.WriteLine($"Adapter: {adapter.GetType().Name}");
        adapter.Send("Backup finished");
    }

    private static void ShowObjectWithoutAdapter(AdapterRegistry<INotifier> notifiers)
    {
        Console.WriteLine("-- Skip objects without an adapter --");

        var devices = new object[] { new SmsGateway(), new FaxMachine(), new ChatBot() };
        foreach (var device in devices)
        {
            if (notifiers.TryAdapt(device, out var notifier))
            {
                notifier.Send("Disk is almost full");
            }
            else
            {
                Console.WriteLine($"{device.GetType().Name}: no adapter is registered, skipped.");
            }
        }

        try
        {
            notifiers.Adapt(new FaxMachine());
        }
        catch (InvalidOperationException exception)
        {
            Console.WriteLine($"Adapt threw InvalidOperationException: {exception.Message}");
        }
    }

    private static void ShowChangedRegistrations(AdapterRegistry<INotifier> notifiers)
    {
        Console.WriteLine("-- Replace and remove registrations --");

        var bot = new ChatBot();
        notifiers.Adapt(bot).Send("Release candidate is ready");

        // Registering a factory for a type that is already registered replaces the previous factory.
        notifiers.Register<ChatBot>(chatBot => new ChatNotifier(chatBot, "#releases"));
        notifiers.Adapt(bot).Send("Release candidate is ready");

        Console.WriteLine($"Removed the registration for ChatBot: {notifiers.Unregister<ChatBot>()}");
        Console.WriteLine($"ChatBot can still be adapted: {notifiers.TryAdapt(bot, out _)}");
        Console.WriteLine($"Registered adapters: {notifiers.Count}");
    }

    private static void ShowNativeImplementation(AdapterRegistry<INotifier> notifiers)
    {
        Console.WriteLine("-- Objects that already implement the target --");

        // An identity registration for the target type itself returns such objects as they are.
        notifiers.Register<INotifier>(notifier => notifier);

        var native = new ConsoleNotifier();
        var adapter = notifiers.Adapt(native);

        Console.WriteLine($"Adapt returned the same object: {ReferenceEquals(adapter, native)}");
        adapter.Send("Hello from a native notifier");
    }

    private static void ShowConcurrentAdaptation(AdapterRegistry<INotifier> notifiers)
    {
        Console.WriteLine("-- Concurrent adaptation --");

        var clients = Enumerable.Range(0, ThreadCount).Select(_ => new MailClient()).ToArray();
        var adapters = new INotifier[ThreadCount];
        using var startSignal = new Barrier(ThreadCount);

        var threads = Enumerable.Range(0, ThreadCount)
            .Select(index => new Thread(() =>
            {
                // Release all threads at the same time so they use the registry together.
                startSignal.SignalAndWait();
                adapters[index] = notifiers.Adapt(clients[index]);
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

        Console.WriteLine($"Threads adapting concurrently: {ThreadCount}");
        Console.WriteLine($"Distinct adapters observed: {adapters.Distinct().Count()}");
    }

    // The target: the only interface the client code knows.
    private interface INotifier
    {
        void Send(string message);
    }

    // The adaptees: classes of three unrelated libraries that cannot be changed.
    private class MailClient
    {
        public virtual void Deliver(string recipient, string subject, string body)
        {
            Console.WriteLine($"[mail] To: {recipient} | Subject: {subject} | {body}");
        }
    }

    private sealed class AuditedMailClient : MailClient
    {
        public override void Deliver(string recipient, string subject, string body)
        {
            Console.WriteLine("[audit] a mail is about to be sent");
            base.Deliver(recipient, subject, body);
        }
    }

    private sealed class SmsGateway
    {
        public void Transmit(string phoneNumber, string text)
        {
            Console.WriteLine($"[sms] {phoneNumber}: {text}");
        }
    }

    private sealed class ChatBot
    {
        public void Post(string channel, string text)
        {
            Console.WriteLine($"[chat] {channel}: {text}");
        }
    }

    private sealed class FaxMachine
    {
    }

    private sealed class MailNotifier : Adapter<MailClient>, INotifier
    {
        private readonly string _recipient;

        public MailNotifier(MailClient client, string recipient) : base(client)
        {
            _recipient = recipient;
        }

        public void Send(string message)
        {
            Adaptee.Deliver(_recipient, "Notification", message);
        }
    }

    private sealed class SmsNotifier : Adapter<SmsGateway>, INotifier
    {
        private readonly string _phoneNumber;

        public SmsNotifier(SmsGateway gateway, string phoneNumber) : base(gateway)
        {
            _phoneNumber = phoneNumber;
        }

        public void Send(string message)
        {
            Adaptee.Transmit(_phoneNumber, message);
        }
    }

    private sealed class ChatNotifier : Adapter<ChatBot>, INotifier
    {
        private readonly string _channel;

        public ChatNotifier(ChatBot bot, string channel) : base(bot)
        {
            _channel = channel;
        }

        public void Send(string message)
        {
            Adaptee.Post(_channel, message);
        }
    }

    private sealed class ConsoleNotifier : INotifier
    {
        public void Send(string message)
        {
            Console.WriteLine($"[console] {message}");
        }
    }
}
