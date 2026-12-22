using DesignPatterns.Samples.Behavioral;
using DesignPatterns.Samples.Creational;
using DesignPatterns.Samples.Pool;
using DesignPatterns.Samples.Structural;

namespace DesignPatterns.Samples;

internal class Program
{
    private static void Main(string[] args)
    {
        Console.WriteLine("Hello, World!");
        SingletonSample.Run();
        ThreadSafeSingletonSample.Run();
        CreatorSample.Run();
        ParameterizedCreatorSample.Run();
        BuilderSample.Run();
        DirectorSample.Run();
        AbstractFactorySample.Run();
        AbstractFactoryRegistrySample.Run();
        PrototypeSample.Run();
        PrototypeRegistrySample.Run();
        AdapterSample.Run();
        AdapterRegistrySample.Run();
        BridgeSample.Run();
        SwitchableBridgeSample.Run();
        ProxySample.Run();
        VirtualProxySample.Run();
        DecoratorSample.Run();
        DecoratorPipelineSample.Run();
        FacadeSample.Run();
        FacadeLifecycleSample.Run();
        FlyweightFactorySample.Run();
        WeakFlyweightFactorySample.Run();
        CompositeSample.Run();
        CompositeHooksSample.Run();
        CompositeTraversalSample.Run();
        ChainOfResponsibilitySample.Run();
        CommandSample.Run();
        CommandHistorySample.Run();
        StateSample.Run();
        StateContextSample.Run();
        TemplateMethodSample.Run();
        ObserverSample.Run();
        MementoSample.Run();
        MementoHistorySample.Run();
        IteratorSample.Run();
        TreeIteratorSample.Run();
        VisitorSample.Run();
        MediatorSample.Run();
        InterpreterSample.Run();
        InterpreterRulesSample.Run();
        StrategySample.Run();
        DelegateStrategySample.Run();
        ObjectPoolSample.Run();
        PooledObjectSample.Run();
    }
}
