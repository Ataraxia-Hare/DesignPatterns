using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class CreatorSample
{
    public static void Run()
    {
        // The loop only depends on Editor and IDocument; each editor subclass decides which document it creates.
        var editors = new Editor[] { new TextEditor(), new SpreadsheetEditor() };

        foreach (var editor in editors)
        {
            editor.NewDocument();
            editor.NewDocument();
            Console.WriteLine($"{editor.GetType().Name} has {editor.OpenDocumentCount} open documents.");
        }
    }

    private interface IDocument
    {
        void Open();
    }

    private sealed class TextDocument : IDocument
    {
        public void Open()
        {
            Console.WriteLine("Opening a text document.");
        }
    }

    private sealed class SpreadsheetDocument : IDocument
    {
        public void Open()
        {
            Console.WriteLine("Opening a spreadsheet document.");
        }
    }

    private abstract class Editor : Creator<IDocument>
    {
        private readonly List<IDocument> _openDocuments = new();

        public int OpenDocumentCount
        {
            get { return _openDocuments.Count; }
        }

        public void NewDocument()
        {
            // The operation obtains its document from the factory method without knowing the concrete type.
            var document = Create();
            document.Open();
        }

        protected override void OnCreate(IDocument product)
        {
            _openDocuments.Add(product);
            Console.WriteLine($"{GetType().Name} created {product.GetType().Name}.");
        }
    }

    private sealed class TextEditor : Editor
    {
        protected override IDocument CreateProduct()
        {
            return new TextDocument();
        }
    }

    private sealed class SpreadsheetEditor : Editor
    {
        protected override IDocument CreateProduct()
        {
            return new SpreadsheetDocument();
        }
    }
}
