using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class BridgeSample
{
    public static void Run()
    {
        var tv = new Tv();
        var radio = new Radio();

        Console.WriteLine("-- One remote, different devices --");
        UseRemote(new RemoteControl(tv));
        UseRemote(new RemoteControl(radio));

        Console.WriteLine("-- A refined remote, the same devices --");
        MuteAndRestore(new AdvancedRemoteControl(tv));
        MuteAndRestore(new AdvancedRemoteControl(radio));
        Console.WriteLine($"Devices now: TV at volume {tv.Volume}, radio at volume {radio.Volume}");
    }

    // The client code only depends on RemoteControl; it cannot tell which device is behind it.
    private static void UseRemote(RemoteControl remote)
    {
        remote.TogglePower();
        remote.VolumeUp();
        remote.VolumeUp();
        remote.VolumeUp();
        remote.VolumeDown();
    }

    private static void MuteAndRestore(AdvancedRemoteControl remote)
    {
        remote.Mute();
        remote.Mute();
    }

    // The implementor: the primitive operations that every device provides.
    private interface IDevice
    {
        bool IsOn { get; }

        int Volume { get; }

        void PowerOn();

        void PowerOff();

        void SetVolume(int volume);
    }

    private sealed class Tv : IDevice
    {
        public bool IsOn { get; private set; }

        public int Volume { get; private set; } = 20;

        public void PowerOn()
        {
            IsOn = true;
            Console.WriteLine("TV: power on");
        }

        public void PowerOff()
        {
            IsOn = false;
            Console.WriteLine("TV: power off");
        }

        public void SetVolume(int volume)
        {
            Volume = Math.Clamp(volume, 0, 100);
            Console.WriteLine($"TV: volume {Volume}");
        }
    }

    private sealed class Radio : IDevice
    {
        private const int MaxVolume = 40;

        public bool IsOn { get; private set; }

        public int Volume { get; private set; } = 20;

        public void PowerOn()
        {
            IsOn = true;
            Console.WriteLine("Radio: power on");
        }

        public void PowerOff()
        {
            IsOn = false;
            Console.WriteLine("Radio: power off");
        }

        // The radio is quieter than the TV. A remote asks for a volume and does not need to know about the limit.
        public void SetVolume(int volume)
        {
            Volume = Math.Clamp(volume, 0, MaxVolume);
            Console.WriteLine(volume > MaxVolume ? $"Radio: volume {Volume} (maximum)" : $"Radio: volume {Volume}");
        }
    }

    // The abstraction: what a user can do, expressed with the primitive operations of any device.
    private class RemoteControl : Bridge<IDevice>
    {
        private const int VolumeStep = 10;

        public RemoteControl(IDevice device) : base(device)
        {
        }

        public void TogglePower()
        {
            var device = Implementor;
            if (device.IsOn)
            {
                device.PowerOff();
            }
            else
            {
                device.PowerOn();
            }
        }

        public void VolumeUp()
        {
            ChangeVolume(VolumeStep);
        }

        public void VolumeDown()
        {
            ChangeVolume(-VolumeStep);
        }

        private void ChangeVolume(int delta)
        {
            var device = Implementor;
            device.SetVolume(device.Volume + delta);
        }
    }

    // A refined abstraction: it adds a feature to every remote without knowing any concrete device.
    private sealed class AdvancedRemoteControl : RemoteControl
    {
        private bool _isMuted;
        private int _volumeBeforeMute;

        public AdvancedRemoteControl(IDevice device) : base(device)
        {
        }

        public void Mute()
        {
            var device = Implementor;
            if (_isMuted)
            {
                device.SetVolume(_volumeBeforeMute);
            }
            else
            {
                _volumeBeforeMute = device.Volume;
                device.SetVolume(0);
            }

            _isMuted = !_isMuted;
        }
    }
}
