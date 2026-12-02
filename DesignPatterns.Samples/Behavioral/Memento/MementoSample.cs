using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class MementoSample
{
    public static void Run()
    {
        var board = new TaskBoard();
        board.Tasks.AddRange(new[] { "Backlog", "In progress" });

        Console.WriteLine("-- Capture an opaque board checkpoint --");
        PrintBoard("Original board", board);
        IMemento checkpoint = board.CreateMemento();
        board.Tasks.RemoveAt(0);
        board.Tasks.Add("Done");
        PrintBoard("After edits", board);

        Console.WriteLine("-- Restore a mutable collection without sharing snapshot state --");
        board.Restore(checkpoint);
        PrintBoard("Restored board", board);
        board.Tasks.Add("Review");
        PrintBoard("Edit restored board", board);
        board.Restore(checkpoint);
        PrintBoard("Restored again", board);
    }

    private static void PrintBoard(string label, TaskBoard board)
    {
        Console.WriteLine($"{label}: {string.Join(", ", board.Tasks)}");
    }

    private sealed class TaskBoard : Originator<List<string>>
    {
        public List<string> Tasks { get; private set; } = new();

        protected override List<string> CaptureState() => new(Tasks);

        protected override void RestoreState(List<string> state) => Tasks = new List<string>(state);
    }
}
