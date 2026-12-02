using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class CommandHistorySample
{
    public static void Run()
    {
        var editor = new TextEditor();
        var history = new CommandHistory();

        Console.WriteLine("-- Edit text through reversible commands --");
        PrintState("Initial", editor, history);
        history.Execute(new ReplaceTextCommand(editor, "Hello"));
        PrintState("First edit", editor, history);
        history.Execute(new ReplaceTextCommand(editor, "Hello, world!"));
        PrintState("Second edit", editor, history);

        Console.WriteLine("-- Undo and redo the same request --");
        history.Undo();
        PrintState("Undo", editor, history);
        history.Redo();
        PrintState("Redo", editor, history);

        Console.WriteLine("-- A new edit replaces the redo branch --");
        history.Undo();
        PrintState("Undo", editor, history);
        history.Execute(new ReplaceTextCommand(editor, "Hello, commands!"));
        PrintState("New edit", editor, history);

        Console.WriteLine("-- Forget history without changing the document --");
        history.Clear();
        PrintState("Cleared", editor, history);
    }

    private static void PrintState(string label, TextEditor editor, CommandHistory history)
    {
        Console.WriteLine($"{label}: \"{editor.Text}\" (undo: {history.UndoCount}, redo: {history.RedoCount})");
    }

    private sealed class TextEditor
    {
        public string Text { get; set; } = string.Empty;
    }

    private sealed class ReplaceTextCommand : Command<TextEditor>, IUndoableCommand
    {
        private readonly string _text;
        private string? _previousText;

        public ReplaceTextCommand(TextEditor receiver, string text) : base(receiver)
        {
            _text = text;
        }

        public override void Execute()
        {
            if (_previousText != null)
            {
                throw new InvalidOperationException("Undo the command before executing it again.");
            }

            _previousText = Receiver.Text;
            Receiver.Text = _text;
        }

        public void Undo()
        {
            Receiver.Text = _previousText ?? throw new InvalidOperationException("The command has not been executed.");
            _previousText = null;
        }
    }
}
