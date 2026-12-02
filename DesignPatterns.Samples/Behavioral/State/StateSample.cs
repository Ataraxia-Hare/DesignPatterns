using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class StateSample
{
    public static void Run()
    {
        var turnstile = new Turnstile();

        Console.WriteLine("-- State-dependent turnstile requests --");
        turnstile.Pass();
        turnstile.InsertCoin();
        turnstile.Pass();
        turnstile.Pass();
        Console.WriteLine($"Successful passages: {turnstile.PassageCount}");
    }

    private sealed class Turnstile : StateContext<IState<Turnstile>>
    {
        public Turnstile() : base(LockedState.Instance)
        {
        }

        public int PassageCount { get; private set; }

        public void Pass()
        {
            CurrentState.Handle(this);
        }

        public void InsertCoin()
        {
            ChangeState(UnlockedState.Instance);
            Console.WriteLine("Coin accepted.");
        }

        public void RecordPassage()
        {
            PassageCount++;
        }

        public void Lock()
        {
            ChangeState(LockedState.Instance);
        }
    }

    private sealed class LockedState : State<Turnstile>
    {
        private LockedState()
        {
        }

        public static LockedState Instance { get; } = new();

        protected override void OnHandle(Turnstile context)
        {
            Console.WriteLine("Passage blocked; insert a coin.");
        }
    }

    private sealed class UnlockedState : State<Turnstile>
    {
        private UnlockedState()
        {
        }

        public static UnlockedState Instance { get; } = new();

        protected override void OnHandle(Turnstile context)
        {
            context.RecordPassage();
            context.Lock();
            Console.WriteLine("Passage allowed; turnstile locked again.");
        }
    }
}
