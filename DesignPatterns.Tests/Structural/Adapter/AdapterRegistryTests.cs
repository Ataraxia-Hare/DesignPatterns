using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="AdapterRegistry{TTarget}"/>.
/// </summary>
/// <remarks>
/// Every test creates its own registry, so the tests are independent of each other and of the test execution order.
/// </remarks>
public class AdapterRegistryTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that an object is adapted with the factory that is registered for its type and that the adapter wraps
    /// that very object.
    /// </summary>
    [Fact]
    public void Adapt_UsesFactoryRegisteredForType_AndPassesAdapteeToIt()
    {
        var registry = new AdapterRegistry<INotifier>();
        registry.Register<MailClient>(client => new Notifier("mail", client));
        var mailClient = new MailClient();

        var notifier = Assert.IsType<Notifier>(registry.Adapt(mailClient));

        Assert.Equal("mail", notifier.Kind);
        Assert.Same(mailClient, notifier.Source);
    }

    /// <summary>
    /// Verifies that the factory is chosen by the run-time type of the object rather than by the type it is declared
    /// with, so that the elements of a heterogeneous collection can be adapted one by one.
    /// </summary>
    [Fact]
    public void Adapt_ChoosesFactory_ByRuntimeTypeOfAdaptee()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<SmsGateway>(registry, "sms");
        RegisterKind<ChatBot>(registry, "chat");
        object[] adaptees = [new SmsGateway(), new ChatBot(), new MailClient()];

        var kinds = adaptees.Select(adaptee => KindOf(registry, adaptee)).ToArray();

        Assert.Equal(new[] { "sms", "chat", "mail" }, kinds);
    }

    /// <summary>
    /// Verifies that a factory registered for a base class also applies to the classes derived from it.
    /// </summary>
    [Fact]
    public void Adapt_UsesBaseClassFactory_ForDerivedClass()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        var auditedClient = new AuditedMailClient();

        var notifier = Assert.IsType<Notifier>(registry.Adapt(auditedClient));

        Assert.Equal("mail", notifier.Kind);
        Assert.Same(auditedClient, notifier.Source);
    }

    /// <summary>
    /// Verifies that the most derived registered class wins, wherever it is in the class hierarchy.
    /// </summary>
    [Fact]
    public void Adapt_UsesMostDerivedRegisteredClass()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<AuditedMailClient>(registry, "audited");

        Assert.Equal("mail", KindOf(registry, new MailClient()));
        Assert.Equal("audited", KindOf(registry, new AuditedMailClient()));
        Assert.Equal("audited", KindOf(registry, new ArchivedMailClient()));
    }

    /// <summary>
    /// Verifies that a factory registered for an interface applies to every type that implements the interface,
    /// directly or through a derived interface.
    /// </summary>
    [Fact]
    public void Adapt_UsesInterfaceFactory_ForImplementingType()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<IAudible>(registry, "audible");

        Assert.Equal("audible", KindOf(registry, new Siren()));
        Assert.Equal("audible", KindOf(registry, new Klaxon()));
    }

    /// <summary>
    /// Verifies that a registered class wins over a registered interface that the object also implements.
    /// </summary>
    [Fact]
    public void Adapt_PrefersClassFactory_OverInterfaceFactory()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<IAudible>(registry, "audible");
        RegisterKind<MailClient>(registry, "mail");

        Assert.Equal("mail", KindOf(registry, new PagingMailClient()));
    }

    /// <summary>
    /// Verifies that a registered interface wins over the fallback registration for <see cref="object"/>.
    /// </summary>
    [Fact]
    public void Adapt_PrefersInterfaceFactory_OverObjectFallback()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<object>(registry, "generic");
        RegisterKind<IAudible>(registry, "audible");

        Assert.Equal("audible", KindOf(registry, new Siren()));
        Assert.Equal("generic", KindOf(registry, new FaxMachine()));
    }

    /// <summary>
    /// Verifies that a registration for <see cref="object"/> adapts every object that no other registration applies
    /// to.
    /// </summary>
    [Fact]
    public void Adapt_UsesObjectFactoryAsFallback_ForUnregisteredTypes()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<object>(registry, "generic");

        Assert.Equal("mail", KindOf(registry, new MailClient()));
        Assert.Equal("generic", KindOf(registry, new FaxMachine()));
        Assert.Equal("generic", KindOf(registry, "text"));
        Assert.Equal("generic", KindOf(registry, new[] { 1, 2, 3 }));
    }

    /// <summary>
    /// Verifies that the most derived interface wins when registrations exist for interfaces that derive from each
    /// other, so that neither an inherited interface nor a diamond of interfaces makes the choice ambiguous.
    /// </summary>
    [Fact]
    public void Adapt_UsesMostDerivedInterfaceFactory_WhenRegisteredInterfacesAreRelated()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<IAudible>(registry, "audible");
        RegisterKind<IVisible>(registry, "visible");
        RegisterKind<IAlert>(registry, "alert");

        Assert.Equal("alert", KindOf(registry, new Klaxon()));
        Assert.Equal("audible", KindOf(registry, new Siren()));
    }

    /// <summary>
    /// Verifies that registrations for several unrelated interfaces that an object implements are reported as
    /// ambiguous instead of choosing one of them arbitrarily.
    /// </summary>
    [Fact]
    public void Adapt_ThrowsInvalidOperationException_WhenUnrelatedInterfacesAreRegistered()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<IAudible>(registry, "audible");
        RegisterKind<IVisible>(registry, "visible");

        var exception = Assert.Throws<InvalidOperationException>(() => registry.Adapt(new Strobe()));

        Assert.Contains(nameof(Strobe), exception.Message);
        Assert.Contains(nameof(IAudible), exception.Message);
        Assert.Contains(nameof(IVisible), exception.Message);
    }

    /// <summary>
    /// Verifies that registering the type of the object itself resolves an ambiguity between unrelated interfaces,
    /// because registered classes are consulted before interfaces.
    /// </summary>
    [Fact]
    public void Adapt_UsesClassFactory_ToResolveAmbiguityBetweenInterfaces()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<IAudible>(registry, "audible");
        RegisterKind<IVisible>(registry, "visible");
        RegisterKind<Strobe>(registry, "strobe");

        Assert.Equal("strobe", KindOf(registry, new Strobe()));
    }

    /// <summary>
    /// Verifies that adapting an object that no registration applies to fails with a descriptive exception.
    /// </summary>
    [Fact]
    public void Adapt_ThrowsInvalidOperationException_WhenNoFactoryIsRegisteredForType()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<IAudible>(registry, "audible");

        var exception = Assert.Throws<InvalidOperationException>(() => registry.Adapt(new FaxMachine()));

        Assert.Contains(nameof(FaxMachine), exception.Message);
    }

    /// <summary>
    /// Verifies that a registration for a derived class does not apply to its base class.
    /// </summary>
    [Fact]
    public void Adapt_ThrowsInvalidOperationException_WhenOnlyDerivedClassIsRegistered()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<AuditedMailClient>(registry, "audited");

        Assert.Throws<InvalidOperationException>(() => registry.Adapt(new MailClient()));
    }

    /// <summary>
    /// Verifies that a null object is rejected.
    /// </summary>
    [Fact]
    public void Adapt_ThrowsArgumentNullException_WhenAdapteeIsNull()
    {
        var registry = new AdapterRegistry<INotifier>();

        Assert.Throws<ArgumentNullException>("adaptee", () => registry.Adapt(null!));
    }

    /// <summary>
    /// Verifies that a factory that returns null is reported as an error instead of handing null to the client.
    /// </summary>
    [Fact]
    public void Adapt_ThrowsInvalidOperationException_WhenFactoryReturnsNull()
    {
        var registry = new AdapterRegistry<INotifier>();
        registry.Register<MailClient>(_ => null!);

        var exception = Assert.Throws<InvalidOperationException>(() => registry.Adapt(new MailClient()));

        Assert.Contains(nameof(MailClient), exception.Message);
    }

    /// <summary>
    /// Verifies that exceptions thrown by the factory reach the caller unchanged.
    /// </summary>
    [Fact]
    public void Adapt_PropagatesException_ThrownByFactory()
    {
        var registry = new AdapterRegistry<INotifier>();
        registry.Register<MailClient>(_ => throw new FormatException("The mail client is not configured."));

        var exception = Assert.Throws<FormatException>(() => registry.Adapt(new MailClient()));

        Assert.Equal("The mail client is not configured.", exception.Message);
    }

    /// <summary>
    /// Verifies that every call creates a new adapter, so that adapters are never shared between callers.
    /// </summary>
    [Fact]
    public void Adapt_ReturnsNewAdapter_OnEveryCall()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        var mailClient = new MailClient();

        var first = Assert.IsType<Notifier>(registry.Adapt(mailClient));
        var second = Assert.IsType<Notifier>(registry.Adapt(mailClient));

        Assert.NotSame(first, second);
        Assert.Same(mailClient, first.Source);
        Assert.Same(mailClient, second.Source);
    }

    /// <summary>
    /// Verifies that an identity factory registered for the target type itself makes the registry return the objects
    /// that already implement the target, so that clients need not tell them apart from objects that need an adapter.
    /// </summary>
    [Fact]
    public void Adapt_ReturnsObjectItself_WhenIdentityFactoryIsRegisteredForTarget()
    {
        var registry = new AdapterRegistry<INotifier>();
        registry.Register<INotifier>(notifier => notifier);
        RegisterKind<MailClient>(registry, "mail");
        var native = new NativeNotifier();

        Assert.Same(native, registry.Adapt(native));
        Assert.IsType<Notifier>(registry.Adapt(new MailClient()));
    }

    /// <summary>
    /// Verifies that the registry works with adapters that derive from <see cref="Adapter{TAdaptee}"/>.
    /// </summary>
    [Fact]
    public void Adapt_ReturnsAdapterDerivedFromAdapterBaseClass()
    {
        var registry = new AdapterRegistry<INotifier>();
        registry.Register<MailClient>(client => new MailNotifier(client));

        var notifier = registry.Adapt(new MailClient());

        Assert.IsType<MailNotifier>(notifier);
        Assert.Equal("[mail] hello", notifier.Send("hello"));
    }

    /// <summary>
    /// Verifies that trying to adapt an object of a registered type returns a new adapter that wraps it.
    /// </summary>
    [Fact]
    public void TryAdapt_ReturnsTrueAndAdapter_WhenFactoryIsRegisteredForType()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        var mailClient = new MailClient();

        var adapted = registry.TryAdapt(mailClient, out var adapter);

        Assert.True(adapted);
        var notifier = Assert.IsType<Notifier>(adapter);
        Assert.Equal("mail", notifier.Kind);
        Assert.Same(mailClient, notifier.Source);
    }

    /// <summary>
    /// Verifies that trying to adapt an object that no registration applies to reports the failure instead of
    /// throwing.
    /// </summary>
    [Fact]
    public void TryAdapt_ReturnsFalseAndNull_WhenNoFactoryIsRegisteredForType()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");

        var adapted = registry.TryAdapt(new FaxMachine(), out var adapter);

        Assert.False(adapted);
        Assert.Null(adapter);
    }

    /// <summary>
    /// Verifies that a null object is rejected.
    /// </summary>
    [Fact]
    public void TryAdapt_ThrowsArgumentNullException_WhenAdapteeIsNull()
    {
        var registry = new AdapterRegistry<INotifier>();

        Assert.Throws<ArgumentNullException>("adaptee", () => registry.TryAdapt(null!, out _));
    }

    /// <summary>
    /// Verifies that an ambiguous choice is an error in the registrations, so it is reported instead of being treated
    /// as a missing registration.
    /// </summary>
    [Fact]
    public void TryAdapt_ThrowsInvalidOperationException_WhenUnrelatedInterfacesAreRegistered()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<IAudible>(registry, "audible");
        RegisterKind<IVisible>(registry, "visible");

        Assert.Throws<InvalidOperationException>(() => registry.TryAdapt(new Strobe(), out _));
    }

    /// <summary>
    /// Verifies that a factory that returns null is reported as an error instead of being treated as a missing
    /// registration.
    /// </summary>
    [Fact]
    public void TryAdapt_ThrowsInvalidOperationException_WhenFactoryReturnsNull()
    {
        var registry = new AdapterRegistry<INotifier>();
        registry.Register<MailClient>(_ => null!);

        Assert.Throws<InvalidOperationException>(() => registry.TryAdapt(new MailClient(), out _));
    }

    /// <summary>
    /// Verifies that trying to adapt the elements of a heterogeneous collection adapts the supported ones and leaves
    /// out the others.
    /// </summary>
    [Fact]
    public void TryAdapt_AdaptsOnlySupportedElements_OfHeterogeneousCollection()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<SmsGateway>(registry, "sms");
        object[] devices = [new MailClient(), new FaxMachine(), new SmsGateway(), "unknown"];

        var kinds = new List<string>();
        foreach (var device in devices)
        {
            if (registry.TryAdapt(device, out var adapter))
            {
                kinds.Add(Assert.IsType<Notifier>(adapter).Kind);
            }
        }

        Assert.Equal(new[] { "mail", "sms" }, kinds);
    }

    /// <summary>
    /// Verifies that a null factory is rejected and does not leave a registration behind.
    /// </summary>
    [Fact]
    public void Register_ThrowsArgumentNullException_WhenFactoryIsNull()
    {
        var registry = new AdapterRegistry<INotifier>();

        Assert.Throws<ArgumentNullException>("adapterFactory", () => registry.Register<MailClient>(null!));

        Assert.False(registry.IsRegistered<MailClient>());
        Assert.Equal(0, registry.Count);
    }

    /// <summary>
    /// Verifies that registering a factory for a type that is already registered replaces the previous factory.
    /// </summary>
    [Fact]
    public void Register_ReplacesFactory_WhenTypeIsAlreadyRegistered()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "old");

        RegisterKind<MailClient>(registry, "new");

        Assert.Equal("new", KindOf(registry, new MailClient()));
        Assert.Equal(1, registry.Count);
    }

    /// <summary>
    /// Verifies that a removed factory is no longer used, while the other registrations stay in place.
    /// </summary>
    [Fact]
    public void Unregister_RemovesFactory_WhenTypeIsRegistered()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<SmsGateway>(registry, "sms");

        var removed = registry.Unregister<MailClient>();

        Assert.True(removed);
        Assert.False(registry.IsRegistered<MailClient>());
        Assert.Throws<InvalidOperationException>(() => registry.Adapt(new MailClient()));
        Assert.Equal("sms", KindOf(registry, new SmsGateway()));
    }

    /// <summary>
    /// Verifies that removing a type that is not registered is reported rather than treated as an error.
    /// </summary>
    [Fact]
    public void Unregister_ReturnsFalse_WhenTypeIsNotRegistered()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");

        Assert.False(registry.Unregister<SmsGateway>());
        Assert.Equal(1, registry.Count);
    }

    /// <summary>
    /// Verifies that removing the factory of a derived class makes the factory of its base class apply again.
    /// </summary>
    [Fact]
    public void Unregister_MakesBaseClassFactoryApply_WhenFactoryOfDerivedClassIsRemoved()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<AuditedMailClient>(registry, "audited");

        registry.Unregister<AuditedMailClient>();

        Assert.Equal("mail", KindOf(registry, new AuditedMailClient()));
    }

    /// <summary>
    /// Verifies that a type is reported as registered exactly while a factory is registered for it.
    /// </summary>
    [Fact]
    public void IsRegistered_ReflectsRegistrations()
    {
        var registry = new AdapterRegistry<INotifier>();
        Assert.False(registry.IsRegistered<MailClient>());

        RegisterKind<MailClient>(registry, "mail");
        Assert.True(registry.IsRegistered<MailClient>());

        registry.Unregister<MailClient>();
        Assert.False(registry.IsRegistered<MailClient>());
    }

    /// <summary>
    /// Verifies that only the exact type is reported as registered, although registrations for base classes and
    /// interfaces also apply to other types.
    /// </summary>
    [Fact]
    public void IsRegistered_ConsidersExactTypeOnly()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<IAudible>(registry, "audible");

        Assert.False(registry.IsRegistered<AuditedMailClient>());
        Assert.False(registry.IsRegistered<Siren>());
        Assert.True(registry.TryAdapt(new AuditedMailClient(), out _));
        Assert.True(registry.TryAdapt(new Siren(), out _));
    }

    /// <summary>
    /// Verifies that the count follows registrations, replacements and removals.
    /// </summary>
    [Fact]
    public void Count_ReflectsNumberOfRegisteredFactories()
    {
        var registry = new AdapterRegistry<INotifier>();
        Assert.Equal(0, registry.Count);

        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<SmsGateway>(registry, "sms");
        Assert.Equal(2, registry.Count);

        RegisterKind<MailClient>(registry, "mail again");
        Assert.Equal(2, registry.Count);

        registry.Unregister<SmsGateway>();
        Assert.Equal(1, registry.Count);
    }

    /// <summary>
    /// Verifies that concurrent requests for the same object each receive their own adapter.
    /// </summary>
    [Fact]
    public void Adapt_ReturnsDistinctAdapters_WhenCalledConcurrently()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        var mailClient = new MailClient();
        var adapters = new INotifier[ConcurrentThreadCount];

        RunConcurrently(index => adapters[index] = registry.Adapt(mailClient));

        Assert.All(adapters, adapter => Assert.Same(mailClient, Assert.IsType<Notifier>(adapter).Source));
        Assert.Equal(ConcurrentThreadCount, adapters.Distinct().Count());
    }

    /// <summary>
    /// Verifies that concurrent requests for objects of different types each use the factory that applies to their
    /// own type.
    /// </summary>
    [Fact]
    public void Adapt_ChoosesFactoryByType_WhenDifferentTypesAreAdaptedConcurrently()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        RegisterKind<SmsGateway>(registry, "sms");
        RegisterKind<IAudible>(registry, "audible");
        RegisterKind<object>(registry, "generic");
        object[] adaptees = [new AuditedMailClient(), new SmsGateway(), new Siren(), new FaxMachine()];
        string[] expectedKinds = ["mail", "sms", "audible", "generic"];

        RunConcurrently(index =>
        {
            var position = index % adaptees.Length;
            var notifier = Assert.IsType<Notifier>(registry.Adapt(adaptees[position]));
            Assert.Equal(expectedKinds[position], notifier.Kind);
            Assert.Same(adaptees[position], notifier.Source);
        });
    }

    /// <summary>
    /// Verifies that concurrent registrations for different types are all retained.
    /// </summary>
    [Fact]
    public void Register_KeepsEveryFactory_WhenCalledConcurrentlyForDifferentTypes()
    {
        var registry = new AdapterRegistry<INotifier>();
        Action<AdapterRegistry<INotifier>>[] registrations =
        [
            target => RegisterKind<MailClient>(target, "mail"),
            target => RegisterKind<SmsGateway>(target, "sms"),
            target => RegisterKind<ChatBot>(target, "chat"),
            target => RegisterKind<FaxMachine>(target, "fax")
        ];

        RunConcurrently(index => registrations[index % registrations.Length](registry));

        Assert.Equal(registrations.Length, registry.Count);
        Assert.Equal("mail", KindOf(registry, new MailClient()));
        Assert.Equal("sms", KindOf(registry, new SmsGateway()));
        Assert.Equal("chat", KindOf(registry, new ChatBot()));
        Assert.Equal("fax", KindOf(registry, new FaxMachine()));
    }

    /// <summary>
    /// Verifies that replacing a factory is atomic: while some threads keep replacing the factory registered for a
    /// type, other threads always find a factory to adapt with.
    /// </summary>
    [Fact]
    public void Adapt_AlwaysFindsFactory_WhileItIsBeingReplaced()
    {
        const int iterations = 200;
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");

        RunConcurrently(index =>
        {
            for (var i = 0; i < iterations; i++)
            {
                if (index % 2 == 0)
                {
                    RegisterKind<MailClient>(registry, "mail");
                }
                else
                {
                    Assert.IsType<Notifier>(registry.Adapt(new MailClient()));
                }
            }
        });

        Assert.Equal(1, registry.Count);
    }

    /// <summary>
    /// Verifies that when several threads remove the same factory, exactly one of them succeeds.
    /// </summary>
    [Fact]
    public void Unregister_SucceedsExactlyOnce_WhenCalledConcurrently()
    {
        var registry = new AdapterRegistry<INotifier>();
        RegisterKind<MailClient>(registry, "mail");
        var results = new bool[ConcurrentThreadCount];

        RunConcurrently(index => results[index] = registry.Unregister<MailClient>());

        Assert.Single(results, result => result);
        Assert.Equal(0, registry.Count);
    }

    private static void RegisterKind<TAdaptee>(AdapterRegistry<INotifier> registry, string kind)
        where TAdaptee : class
    {
        registry.Register<TAdaptee>(adaptee => new Notifier(kind, adaptee));
    }

    private static string KindOf(AdapterRegistry<INotifier> registry, object adaptee)
    {
        return Assert.IsType<Notifier>(registry.Adapt(adaptee)).Kind;
    }

    private static void RunConcurrently(Action<int> action)
    {
        var failures = new Exception?[ConcurrentThreadCount];
        using var startSignal = new Barrier(ConcurrentThreadCount);

        var threads = Enumerable.Range(0, ConcurrentThreadCount)
            .Select(index => new Thread(() =>
            {
                try
                {
                    startSignal.SignalAndWait();
                    action(index);
                }
                catch (Exception exception)
                {
                    failures[index] = exception;
                }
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

        Assert.All(failures, failure => Assert.Null(failure));
    }

    private interface INotifier
    {
        string Send(string message);
    }

    private interface IAudible
    {
    }

    private interface IVisible
    {
    }

    private interface IAlert : IAudible, IVisible
    {
    }

    private sealed class Notifier : INotifier
    {
        public Notifier(string kind, object source)
        {
            Kind = kind;
            Source = source;
        }

        public string Kind { get; }

        public object Source { get; }

        public string Send(string message)
        {
            return $"{Kind}: {message}";
        }
    }

    private sealed class NativeNotifier : INotifier
    {
        public string Send(string message)
        {
            return message;
        }
    }

    private class MailClient
    {
        public string Deliver(string text)
        {
            return $"[mail] {text}";
        }
    }

    private class AuditedMailClient : MailClient
    {
    }

    private sealed class ArchivedMailClient : AuditedMailClient
    {
    }

    private sealed class PagingMailClient : MailClient, IAudible
    {
    }

    private sealed class SmsGateway
    {
    }

    private sealed class ChatBot
    {
    }

    private sealed class FaxMachine
    {
    }

    private sealed class Siren : IAudible
    {
    }

    private sealed class Strobe : IAudible, IVisible
    {
    }

    private sealed class Klaxon : IAlert
    {
    }

    private sealed class MailNotifier : Adapter<MailClient>, INotifier
    {
        public MailNotifier(MailClient client) : base(client)
        {
        }

        public string Send(string message)
        {
            return Adaptee.Deliver(message);
        }
    }
}
