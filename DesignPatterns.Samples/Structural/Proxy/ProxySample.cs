using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class ProxySample
{
    public static void Run()
    {
        var repository = new DocumentRepository();
        IDocumentRepository editor = new AuditedDocumentRepository(repository, "alice", canEdit: true);
        IDocumentRepository viewer = new AuditedDocumentRepository(repository, "bob", canEdit: false);

        Console.WriteLine("-- Forward to the real subject --");
        Publish(editor, "Welcome to the team.");

        Console.WriteLine("-- Deny access --");
        try
        {
            Publish(viewer, "Nothing to see here.");
        }
        catch (UnauthorizedAccessException exception)
        {
            Console.WriteLine($"Caught: {exception.Message}");
        }

        Console.WriteLine($"Handbook in the repository: {repository.Load("handbook")}");
        Console.WriteLine($"Saves that reached the repository: {repository.SaveCount}");

        Console.WriteLine("-- Failure in the real subject --");
        try
        {
            editor.Load("roadmap");
        }
        catch (KeyNotFoundException exception)
        {
            Console.WriteLine($"Caught: {exception.Message}");
        }
    }

    // The client code only depends on IDocumentRepository; it cannot tell whether it talks to a proxy.
    private static void Publish(IDocumentRepository repository, string content)
    {
        repository.Save("handbook", content);
        Console.WriteLine($"Published: {repository.Load("handbook")}");
    }

    private interface IDocumentRepository
    {
        string Load(string name);

        void Save(string name, string content);
    }

    private sealed class DocumentRepository : IDocumentRepository
    {
        private readonly Dictionary<string, string> _documents = new();

        public int SaveCount { get; private set; }

        public string Load(string name)
        {
            return _documents.TryGetValue(name, out var content)
                ? content
                : throw new KeyNotFoundException($"The document '{name}' does not exist.");
        }

        public void Save(string name, string content)
        {
            _documents[name] = content;
            SaveCount++;
        }
    }

    private sealed class AuditedDocumentRepository : Proxy<IDocumentRepository>, IDocumentRepository
    {
        private readonly bool _canEdit;
        private readonly string _user;

        public AuditedDocumentRepository(IDocumentRepository repository, string user, bool canEdit) : base(repository)
        {
            _user = user;
            _canEdit = canEdit;
        }

        public string Load(string name)
        {
            return Invoke(repository => repository.Load(name));
        }

        public void Save(string name, string content)
        {
            Invoke(repository => repository.Save(name, content));
        }

        protected override void OnInvoking(string operationName)
        {
            // Deny the operation before it reaches the repository.
            if (operationName == nameof(Save) && !_canEdit)
            {
                Console.WriteLine($"[audit] {_user}: {operationName} denied");
                throw new UnauthorizedAccessException($"{_user} is not allowed to call {operationName}.");
            }

            Console.WriteLine($"[audit] {_user}: {operationName} started");
        }

        protected override void OnInvoked(string operationName)
        {
            Console.WriteLine($"[audit] {_user}: {operationName} succeeded");
        }

        protected override void OnInvocationFailed(string operationName, Exception exception)
        {
            Console.WriteLine($"[audit] {_user}: {operationName} failed ({exception.GetType().Name})");
        }
    }
}
