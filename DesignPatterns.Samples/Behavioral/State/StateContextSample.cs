using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class StateContextSample
{
    public static void Run()
    {
        var player = new Player();

        Console.WriteLine("-- Domain-specific playback states --");
        Console.WriteLine($"Initial: {player.StateName}");
        player.TogglePlayback();
        Console.WriteLine($"Play: {player.StateName}");
        player.TogglePlayback();
        Console.WriteLine($"Pause: {player.StateName}");
        player.TogglePlayback();
        Console.WriteLine($"Resume: {player.StateName}");
        player.Stop();
        Console.WriteLine($"Stop: {player.StateName}");
        player.Stop();
        Console.WriteLine($"Stop again: {player.StateName}");
    }

    private interface IPlaybackState
    {
        string Name { get; }

        void TogglePlayback(Player player);

        void Stop(Player player);
    }

    private sealed class Player : StateContext<IPlaybackState>
    {
        public Player() : base(StoppedState.Instance)
        {
        }

        public string StateName
        {
            get { return CurrentState.Name; }
        }

        public void TogglePlayback()
        {
            CurrentState.TogglePlayback(this);
        }

        public void Stop()
        {
            CurrentState.Stop(this);
        }

        public void TransitionTo(IPlaybackState state)
        {
            ChangeState(state);
        }
    }

    private sealed class StoppedState : IPlaybackState
    {
        private StoppedState()
        {
        }

        public static StoppedState Instance { get; } = new();

        public string Name
        {
            get { return "Stopped"; }
        }

        public void TogglePlayback(Player player)
        {
            player.TransitionTo(PlayingState.Instance);
        }

        public void Stop(Player player)
        {
            Console.WriteLine("Playback is already stopped.");
        }
    }

    private sealed class PlayingState : IPlaybackState
    {
        private PlayingState()
        {
        }

        public static PlayingState Instance { get; } = new();

        public string Name
        {
            get { return "Playing"; }
        }

        public void TogglePlayback(Player player)
        {
            player.TransitionTo(PausedState.Instance);
        }

        public void Stop(Player player)
        {
            player.TransitionTo(StoppedState.Instance);
        }
    }

    private sealed class PausedState : IPlaybackState
    {
        private PausedState()
        {
        }

        public static PausedState Instance { get; } = new();

        public string Name
        {
            get { return "Paused"; }
        }

        public void TogglePlayback(Player player)
        {
            player.TransitionTo(PlayingState.Instance);
        }

        public void Stop(Player player)
        {
            player.TransitionTo(StoppedState.Instance);
        }
    }
}
