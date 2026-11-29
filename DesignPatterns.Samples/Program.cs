using DesignPatterns.Samples.Creational;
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
        BridgeSample.Run();
        SwitchableBridgeSample.Run();
        ProxySample.Run();
        VirtualProxySample.Run();
    }
}
