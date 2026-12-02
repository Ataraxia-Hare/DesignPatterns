using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class CompositeHooksSample
{
    public static void Run()
    {
        var root = new Folder("root");
        var reports = new Folder("reports");
        var report = new FileItem("summary.csv", 10);
        root.Add(reports);
        reports.Add(report);

        Console.WriteLine("-- Parent references and cached sizes --");
        Console.WriteLine($"Initial size: {root.Size} KB (cached: {root.IsSizeCached})");

        report.Size = 14;
        Console.WriteLine($"After file update: {root.Size} KB (cached: {root.IsSizeCached})");
        Console.WriteLine($"Full path: {report.FullPath}");

        var other = new Folder("other");
        try
        {
            other.Add(report);
        }
        catch (InvalidOperationException exception)
        {
            Console.WriteLine($"Second parent rejected: {exception.Message}");
        }

        reports.Remove(report);
        other.Add(report);
        Console.WriteLine($"After moving the file: {report.FullPath}");
    }

    private interface IFileSystemItem
    {
        string Name { get; }

        int Size { get; }

        Folder? Parent { get; set; }

        string FullPath { get; }
    }

    private sealed class FileItem : IFileSystemItem
    {
        private int _size;

        public FileItem(string name, int size)
        {
            Name = name;
            _size = size;
        }

        public string Name { get; }

        public int Size
        {
            get { return _size; }
            set
            {
                if (_size != value)
                {
                    _size = value;
                    Parent?.InvalidateSize();
                }
            }
        }

        public Folder? Parent { get; set; }

        public string FullPath
        {
            get { return Parent == null ? Name : $"{Parent.FullPath}/{Name}"; }
        }
    }

    private sealed class Folder : Composite<IFileSystemItem>, IFileSystemItem
    {
        private int? _cachedSize;

        public Folder(string name)
        {
            Name = name;
        }

        public bool IsSizeCached
        {
            get { return _cachedSize.HasValue; }
        }

        public string Name { get; }

        public Folder? Parent { get; set; }

        public int Size
        {
            get
            {
                if (!_cachedSize.HasValue)
                {
                    _cachedSize = Children.Sum(child => child.Size);
                }

                return _cachedSize.Value;
            }
        }

        public string FullPath
        {
            get { return Parent == null ? Name : $"{Parent.FullPath}/{Name}"; }
        }

        public void InvalidateSize()
        {
            _cachedSize = null;
            Parent?.InvalidateSize();
        }

        protected override void OnChildAdding(IFileSystemItem child)
        {
            if (child.Parent != null)
            {
                throw new InvalidOperationException($"{child.Name} already belongs to {child.Parent.Name}.");
            }
        }

        protected override void OnChildAdded(IFileSystemItem child)
        {
            child.Parent = this;
            InvalidateSize();
        }

        protected override void OnChildRemoved(IFileSystemItem child)
        {
            child.Parent = null;
            InvalidateSize();
        }
    }
}
