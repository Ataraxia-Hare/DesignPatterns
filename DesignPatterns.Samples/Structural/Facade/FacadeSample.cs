using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class FacadeSample
{
    public static void Run()
    {
        Console.WriteLine("-- Home theater facade --");

        using var theater = new HomeTheaterFacade();
        theater.ListenToMusic("jazz");
        theater.WatchMovie("The Grand Adventure");
        theater.EndMovie();
    }

    private sealed class HomeTheaterFacade : Facade
    {
        public HomeTheaterFacade()
        {
            Register<Amplifier>(() => new Amplifier());
            Register<StreamingPlayer>(() => new StreamingPlayer(Get<Amplifier>()));
            Register<Projector>(() => new Projector());
            Register<TheaterLights>(() => new TheaterLights());
        }

        public void ListenToMusic(string genre)
        {
            Get<StreamingPlayer>().PlayMusic(genre);
        }

        public void WatchMovie(string title)
        {
            Get<TheaterLights>().Dim();
            Get<Projector>().Show(title);
            Get<Amplifier>().SetVolume(8);
            Get<StreamingPlayer>().PlayMovie(title);
        }

        public void EndMovie()
        {
            Get<StreamingPlayer>().Stop();
            Get<Projector>().TurnOff();
            Get<TheaterLights>().Brighten();
            Get<Amplifier>().TurnOff();
        }
    }

    private sealed class Amplifier
    {
        public Amplifier()
        {
            Console.WriteLine("Amplifier created.");
        }

        public void PlayMusic(string genre)
        {
            Console.WriteLine($"Amplifier is playing {genre} music.");
        }

        public void SetVolume(int volume)
        {
            Console.WriteLine($"Amplifier volume set to {volume}.");
        }

        public void TurnOff()
        {
            Console.WriteLine("Amplifier turned off.");
        }
    }

    private sealed class StreamingPlayer
    {
        private readonly Amplifier _amplifier;

        public StreamingPlayer(Amplifier amplifier)
        {
            _amplifier = amplifier;
            Console.WriteLine("Streaming player created.");
        }

        public void PlayMusic(string genre)
        {
            _amplifier.PlayMusic(genre);
        }

        public void PlayMovie(string title)
        {
            Console.WriteLine($"Playing movie: {title}.");
        }

        public void Stop()
        {
            Console.WriteLine("Streaming player stopped.");
        }
    }

    private sealed class Projector
    {
        public Projector()
        {
            Console.WriteLine("Projector created.");
        }

        public void Show(string title)
        {
            Console.WriteLine($"Projector showing: {title}.");
        }

        public void TurnOff()
        {
            Console.WriteLine("Projector turned off.");
        }
    }

    private sealed class TheaterLights
    {
        public TheaterLights()
        {
            Console.WriteLine("Theater lights created.");
        }

        public void Dim()
        {
            Console.WriteLine("Theater lights dimmed.");
        }

        public void Brighten()
        {
            Console.WriteLine("Theater lights brightened.");
        }
    }
}
