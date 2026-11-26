using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class SingletonSample
{
    public static void Run()
    {
        Console.WriteLine(CaseSingleton.Instance.ToString());
        CaseSingleton.Instance.DoSomething();
    }

    private class CaseSingleton : Singleton<CaseSingleton>
    {
        protected override void OnCreate()
        {
            Console.WriteLine("CaseSingleton instance created.");
        }

        public override string ToString()
        {
            return "CaseSingleton instance";
        }

        public void DoSomething()
        {
            Console.WriteLine("Doing something in CaseSingleton.");
        }
    }
}
