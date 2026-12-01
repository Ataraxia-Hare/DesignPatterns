using System.Runtime.CompilerServices;
using System.Text;
using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class WeakFlyweightFactorySample
{
    public static void Run()
    {
        Console.WriteLine("Flyweight pattern with a weak pool:");

        var createdGlyphs = 0;
        var factory = new WeakFlyweightFactory<char, IGlyph>(symbol =>
        {
            Interlocked.Increment(ref createdGlyphs);
            return new Glyph(symbol);
        });

        var firstLine = RenderAndReleaseLine(factory);
        WaitUntilCollected(firstLine);
        Console.WriteLine($"Line collected: {!firstLine.TryGetTarget(out _)}");
        Console.WriteLine($"Live glyphs after collection: {factory.Count}");

        RenderAndReleaseLine(factory);
        Console.WriteLine($"Glyphs created after rendering twice: {createdGlyphs}");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<TextLine> RenderAndReleaseLine(WeakFlyweightFactory<char, IGlyph> factory)
    {
        const string text = "hello";
        var glyphs = text.Select(symbol => factory.GetFlyweight(symbol)).ToArray();
        var line = new TextLine(glyphs);

        Console.WriteLine($"Rendered line: {line.Render()}");
        Console.WriteLine($"Live glyphs: {factory.Count}");
        return new WeakReference<TextLine>(line);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void WaitUntilCollected(WeakReference<TextLine> weakReference)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            if (!weakReference.TryGetTarget(out _))
            {
                return;
            }

            Thread.Sleep(10);
        }

        throw new InvalidOperationException("The sample line was not collected after repeated full collections.");
    }

    private interface IGlyph
    {
        string RenderAt(int position);
    }

    private sealed class Glyph : IGlyph
    {
        private readonly char _symbol;

        public Glyph(char symbol)
        {
            _symbol = symbol;
        }

        public string RenderAt(int position)
        {
            return $"{_symbol}@{position}";
        }
    }

    private sealed class TextLine
    {
        private readonly IGlyph[] _glyphs;

        public TextLine(IGlyph[] glyphs)
        {
            _glyphs = glyphs;
        }

        public string Render()
        {
            var rendered = new StringBuilder();
            for (var index = 0; index < _glyphs.Length; index++)
            {
                if (index > 0)
                {
                    rendered.Append(' ');
                }

                rendered.Append(_glyphs[index].RenderAt(index));
            }

            return rendered.ToString();
        }
    }
}
