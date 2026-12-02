using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class CommandSample
{
    public static void Run()
    {
        var livingRoom = new Light("Living room");
        var desk = new Light("Desk");
        var remote = new RemoteControl();

        Console.WriteLine("-- Queue requests without executing them --");
        remote.Enqueue(new SwitchOnCommand(livingRoom));
        remote.Enqueue(new SetBrightnessCommand(livingRoom, 40));
        remote.Enqueue(new SwitchOnCommand(desk));
        remote.Enqueue(new SwitchOffCommand(livingRoom));
        Console.WriteLine($"Living room is on before replay: {livingRoom.IsOn}");
        Console.WriteLine($"Queued commands: {remote.Count}");

        Console.WriteLine("-- Invoke different commands through one contract --");
        remote.ExecuteAll();
        Console.WriteLine($"Queued commands after replay: {remote.Count}");
    }

    private sealed class RemoteControl
    {
        private readonly Queue<ICommand> _commands = new();

        public int Count
        {
            get { return _commands.Count; }
        }

        public void Enqueue(ICommand command)
        {
            _commands.Enqueue(command);
        }

        public void ExecuteAll()
        {
            while (_commands.Count > 0)
            {
                _commands.Peek().Execute();
                _commands.Dequeue();
            }
        }
    }

    private sealed class Light
    {
        private readonly string _name;

        public Light(string name)
        {
            _name = name;
        }

        public bool IsOn { get; private set; }

        public void SwitchOn()
        {
            IsOn = true;
            Console.WriteLine($"[{_name}] on");
        }

        public void SwitchOff()
        {
            IsOn = false;
            Console.WriteLine($"[{_name}] off");
        }

        public void SetBrightness(int percentage)
        {
            if (percentage is < 0 or > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(percentage));
            }

            Console.WriteLine($"[{_name}] brightness: {percentage}%");
        }
    }

    private sealed class SwitchOnCommand : Command<Light>
    {
        public SwitchOnCommand(Light receiver) : base(receiver)
        {
        }

        public override void Execute()
        {
            Receiver.SwitchOn();
        }
    }

    private sealed class SwitchOffCommand : Command<Light>
    {
        public SwitchOffCommand(Light receiver) : base(receiver)
        {
        }

        public override void Execute()
        {
            Receiver.SwitchOff();
        }
    }

    private sealed class SetBrightnessCommand : Command<Light>
    {
        private readonly int _percentage;

        public SetBrightnessCommand(Light receiver, int percentage) : base(receiver)
        {
            _percentage = percentage;
        }

        public override void Execute()
        {
            Receiver.SetBrightness(_percentage);
        }
    }
}
