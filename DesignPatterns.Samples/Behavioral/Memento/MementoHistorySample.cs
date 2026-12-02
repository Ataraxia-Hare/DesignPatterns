using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class MementoHistorySample
{
    public static void Run()
    {
        var editor = new TextEditor();
        var history = new MementoHistory(editor);

        Console.WriteLine("-- Save state before each text edit --");
        PrintState("Initial", editor, history);
        history.Save();
        editor.ReplaceText("Hello");
        PrintState("First edit", editor, history);
        history.Save();
        editor.ReplaceText("Hello, world!");
        PrintState("Second edit", editor, history);

        Console.WriteLine("-- Undo and redo text and cursor together --");
        history.Undo();
        PrintState("Undo", editor, history);
        history.Redo();
        PrintState("Redo", editor, history);

        Console.WriteLine("-- A new checkpoint replaces the redo branch --");
        history.Undo();
        history.Save();
        editor.ReplaceText("Hello, snapshots!");
        PrintState("New edit", editor, history);

        Console.WriteLine("-- Forget snapshots without changing the editor --");
        history.Clear();
        PrintState("Cleared", editor, history);
    }

    private static void PrintState(string label, TextEditor editor, MementoHistory history)
    {
        Console.WriteLine(
            $"{label}: \"{editor.Text}\" (cursor: {editor.Cursor}, undo: {history.UndoCount}, redo: {history.RedoCount})");
    }

    private sealed class TextEditor : Originator<(string Text, int Cursor)>
    {
        public string Text { get; private set; } = string.Empty;

        public int Cursor { get; private set; }

        public void ReplaceText(string text)
        {
            Text = text;
            Cursor = text.Length;
        }

        protected override (string Text, int Cursor) CaptureState()
        {
            return (Text, Cursor);
        }

        protected override void RestoreState((string Text, int Cursor) state)
        {
            Text = state.Text;
            Cursor = state.Cursor;
        }
    }
}
