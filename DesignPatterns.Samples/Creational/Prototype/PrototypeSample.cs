using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class PrototypeSample
{
    public static void Run()
    {
        Console.WriteLine("-- Shallow copy (default behavior) --");
        CloneAndEdit(new Document("Quarterly report", "finance"));

        Console.WriteLine("-- Deep copy (OnCloned override) --");
        CloneAndEdit(new DeepDocument("Quarterly report", "finance"));
    }

    // The client code only depends on Document; how deeply a document is copied is decided by the prototype class.
    private static void CloneAndEdit(Document template)
    {
        var constructorCallsBefore = Document.ConstructorCalls;
        var copy = template.Clone();
        var constructorCallsDuringClone = Document.ConstructorCalls - constructorCallsBefore;

        copy.Title = "Quarterly report Q3";
        copy.Tags.Add("q3");

        Console.WriteLine($"Template: {template}");
        Console.WriteLine($"Copy ({copy.GetType().Name}): {copy}");
        Console.WriteLine($"Tags list shared with the template: {ReferenceEquals(template.Tags, copy.Tags)}");
        Console.WriteLine($"Constructor calls during Clone(): {constructorCallsDuringClone}");
    }

    private class Document : Prototype<Document>
    {
        public Document(string title, params string[] tags)
        {
            ConstructorCalls++;
            Title = title;
            Tags = new List<string>(tags);
        }

        public static int ConstructorCalls { get; private set; }

        public string Title { get; set; }

        public List<string> Tags { get; protected set; }

        public override string ToString()
        {
            return $"{Title} [{string.Join(", ", Tags)}]";
        }
    }

    private sealed class DeepDocument : Document
    {
        public DeepDocument(string title, params string[] tags) : base(title, tags)
        {
        }

        protected override void OnCloned(Document source)
        {
            // The fields were copied as-is, so give the clone its own list instead of sharing the template's list.
            Tags = new List<string>(source.Tags);
        }
    }
}
