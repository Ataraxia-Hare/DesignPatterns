using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="Bridge{TImplementor}"/>.
/// </summary>
/// <remarks>
/// Every test creates its own abstractions and implementors and none of them keeps static state, so the tests are
/// independent of each other and of the test execution order.
/// </remarks>
public class BridgeTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that the constructor rejects a missing implementor and reports the offending parameter.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenImplementorIsNull()
    {
        Assert.Throws<ArgumentNullException>("implementor", () => new Document(null!));
    }

    /// <summary>
    /// Verifies that the abstraction exposes exactly the implementor it was created with, and that the implementor
    /// does not change while the abstraction is used.
    /// </summary>
    [Fact]
    public void Implementor_ReturnsTheInstanceGivenToTheConstructor_ForTheWholeLifetime()
    {
        var renderer = new PlainRenderer();
        var document = new Document(renderer);

        Assert.Same(renderer, document.CurrentRenderer);

        _ = document.Render("report", "revenue");

        Assert.Same(renderer, document.CurrentRenderer);
    }

    /// <summary>
    /// Verifies that creating the abstraction does not call the implementor.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotInvokeImplementor()
    {
        var renderer = new RecordingRenderer();

        _ = new Document(renderer);

        Assert.Empty(renderer.Calls);
    }

    /// <summary>
    /// Verifies that an operation of the abstraction is carried out by the primitive operations of the implementor,
    /// in the order the abstraction calls them.
    /// </summary>
    [Fact]
    public void Operation_DelegatesPrimitiveStepsToImplementor_InOrder()
    {
        var renderer = new RecordingRenderer();
        var document = new Document(renderer);

        var result = document.Render("report", "revenue", "costs");

        Assert.Equal("report\nrevenue\ncosts", result);
        Assert.Equal(new[] { "title:report", "line:revenue", "line:costs" }, renderer.Calls);
    }

    /// <summary>
    /// Verifies that the same abstraction produces different results when it is given different implementors,
    /// without any change to the abstraction itself.
    /// </summary>
    [Fact]
    public void Operation_ProducesDifferentResults_WithDifferentImplementors()
    {
        var plain = new Document(new PlainRenderer());
        var markdown = new Document(new MarkdownRenderer());

        Assert.Equal("REPORT\nrevenue\ncosts", plain.Render("report", "revenue", "costs"));
        Assert.Equal("# report\n- revenue\n- costs", markdown.Render("report", "revenue", "costs"));
    }

    /// <summary>
    /// Verifies that a refined abstraction reuses the implementor held by the base class and can vary the behavior
    /// of the abstraction independently of the implementor.
    /// </summary>
    [Fact]
    public void RefinedAbstraction_UsesInheritedImplementor_ToCustomizeTheOperation()
    {
        var plain = new NumberedDocument(new PlainRenderer());
        var markdown = new NumberedDocument(new MarkdownRenderer());

        Assert.Equal("REPORT\n1. revenue\n2. costs", plain.Render("report", "revenue", "costs"));
        Assert.Equal("# report\n- 1. revenue\n- 2. costs", markdown.Render("report", "revenue", "costs"));
    }

    /// <summary>
    /// Verifies that every abstraction can be combined with every implementor.
    /// </summary>
    [Fact]
    public void Abstractions_CombineWithEveryImplementor_WithoutAClassPerCombination()
    {
        Func<IRenderer, Document>[] abstractions =
        [
            renderer => new Document(renderer),
            renderer => new NumberedDocument(renderer)
        ];
        Func<IRenderer>[] implementors = [() => new PlainRenderer(), () => new MarkdownRenderer()];
        var expected = new[]
        {
            "REPORT\nrevenue",
            "# report\n- revenue",
            "REPORT\n1. revenue",
            "# report\n- 1. revenue",
        };

        var results = abstractions
            .SelectMany(abstraction => implementors, (abstraction, implementor) => abstraction(implementor()))
            .Select(document => document.Render("report", "revenue"))
            .ToArray();

        Assert.Equal(expected, results);
    }

    /// <summary>
    /// Verifies that several abstractions can share one implementor and that each of them reaches that same
    /// instance.
    /// </summary>
    [Fact]
    public void Implementor_CanBeSharedBetweenAbstractions()
    {
        var renderer = new RecordingRenderer();
        var document = new Document(renderer);
        var numbered = new NumberedDocument(renderer);

        _ = document.Render("first");
        _ = numbered.Render("second", "line");

        Assert.Same(renderer, document.CurrentRenderer);
        Assert.Same(renderer, numbered.CurrentRenderer);
        Assert.Equal(new[] { "title:first", "title:second", "line:1. line" }, renderer.Calls);
    }

    /// <summary>
    /// Verifies that abstractions created with different implementors stay independent of each other.
    /// </summary>
    [Fact]
    public void Abstractions_StayIndependent_WhenCreatedWithDifferentImplementors()
    {
        var firstRenderer = new RecordingRenderer();
        var secondRenderer = new RecordingRenderer();
        var first = new Document(firstRenderer);
        var second = new Document(secondRenderer);

        _ = first.Render("one");

        Assert.Equal(new[] { "title:one" }, firstRenderer.Calls);
        Assert.Empty(secondRenderer.Calls);
        Assert.NotSame(first.CurrentRenderer, second.CurrentRenderer);
    }

    /// <summary>
    /// Verifies that the implementor can be read from multiple threads at the same time and that every thread sees
    /// the same instance.
    /// </summary>
    [Fact]
    public void Implementor_ReturnsSameInstance_WhenReadConcurrently()
    {
        var renderer = new PlainRenderer();
        var document = new Document(renderer);
        var observed = new IRenderer[ConcurrentThreadCount];

        RunConcurrently(index => observed[index] = document.CurrentRenderer);

        Assert.All(observed, implementor => Assert.Same(renderer, implementor));
    }

    /// <summary>
    /// Verifies that one abstraction with a stateless implementor can be used from multiple threads at the same time
    /// and that every call produces the correct result.
    /// </summary>
    [Fact]
    public void Operation_ProducesCorrectResult_WhenCalledConcurrently()
    {
        var document = new NumberedDocument(new MarkdownRenderer());
        var results = new string[ConcurrentThreadCount];

        RunConcurrently(index => results[index] = document.Render("report", "revenue", "costs"));

        Assert.All(results, result => Assert.Equal("# report\n- 1. revenue\n- 2. costs", result));
    }

    private static void RunConcurrently(Action<int> action)
    {
        var failures = new Exception?[ConcurrentThreadCount];
        using var startSignal = new Barrier(ConcurrentThreadCount);

        var threads = Enumerable.Range(0, ConcurrentThreadCount)
            .Select(index => new Thread(() =>
            {
                try
                {
                    startSignal.SignalAndWait();
                    action(index);
                }
                catch (Exception exception)
                {
                    failures[index] = exception;
                }
            }))
            .ToArray();

        foreach (var thread in threads)
        {
            thread.Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Assert.All(failures, failure => Assert.Null(failure));
    }

    private interface IRenderer
    {
        string RenderTitle(string text);

        string RenderLine(string text);
    }

    private sealed class PlainRenderer : IRenderer
    {
        public string RenderTitle(string text)
        {
            return text.ToUpperInvariant();
        }

        public string RenderLine(string text)
        {
            return text;
        }
    }

    private sealed class MarkdownRenderer : IRenderer
    {
        public string RenderTitle(string text)
        {
            return $"# {text}";
        }

        public string RenderLine(string text)
        {
            return $"- {text}";
        }
    }

    private sealed class RecordingRenderer : IRenderer
    {
        public List<string> Calls { get; } = [];

        public string RenderTitle(string text)
        {
            Calls.Add($"title:{text}");
            return text;
        }

        public string RenderLine(string text)
        {
            Calls.Add($"line:{text}");
            return text;
        }
    }

    private class Document : Bridge<IRenderer>
    {
        public Document(IRenderer renderer)
            : base(renderer)
        {
        }

        public IRenderer CurrentRenderer
        {
            get { return Implementor; }
        }

        public virtual string Render(string title, params string[] lines)
        {
            var parts = new List<string> { Implementor.RenderTitle(title) };
            parts.AddRange(lines.Select(line => Implementor.RenderLine(line)));
            return string.Join("\n", parts);
        }
    }

    private sealed class NumberedDocument : Document
    {
        public NumberedDocument(IRenderer renderer)
            : base(renderer)
        {
        }

        public override string Render(string title, params string[] lines)
        {
            var parts = new List<string> { Implementor.RenderTitle(title) };
            parts.AddRange(lines.Select((line, index) => Implementor.RenderLine($"{index + 1}. {line}")));
            return string.Join("\n", parts);
        }
    }
}
