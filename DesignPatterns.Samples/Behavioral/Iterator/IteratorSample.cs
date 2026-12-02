using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class IteratorSample
{
    public static void Run()
    {
        var playlist = new Playlist("Intro", "Northern Lights", "Finale");

        Console.WriteLine("-- Traverse a playlist without exposing its storage --");
        foreach (var track in playlist)
        {
            Console.WriteLine($"Track: {track}");
        }

        Console.WriteLine("-- Reverse the traversal with another iterator --");
        using var reverse = playlist.CreateReverseIterator();
        while (reverse.MoveNext())
        {
            Console.WriteLine($"Reverse: {reverse.Current}");
        }

        Console.WriteLine("-- Interleave independent playlist cursors --");
        using var first = playlist.CreateIterator();
        using var second = playlist.CreateIterator();
        first.MoveNext();
        first.MoveNext();
        second.MoveNext();
        Console.WriteLine($"First cursor: {first.Current}");
        Console.WriteLine($"Second cursor: {second.Current}");

        Console.WriteLine("-- Reset and replay a cursor --");
        first.Reset();
        first.MoveNext();
        Console.WriteLine($"After reset: {first.Current}");
    }

    private sealed class Playlist : Aggregate<string>
    {
        private readonly IReadOnlyList<string> _tracks;

        public Playlist(params string[] tracks)
        {
            _tracks = tracks;
        }

        public override IEnumerator<string> CreateIterator()
        {
            return new ReadOnlyListIterator<string>(_tracks);
        }

        public IEnumerator<string> CreateReverseIterator()
        {
            return new ReadOnlyListIterator<string>(_tracks, reverse: true);
        }
    }
}
