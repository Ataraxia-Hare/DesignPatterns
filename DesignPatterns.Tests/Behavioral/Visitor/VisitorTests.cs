using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for typed Visitor contracts and guarded element dispatch.
/// </summary>
public class VisitorTests
{
    /// <summary>
    /// Verifies that a null visitor is rejected before the element hook runs.
    /// </summary>
    [Fact]
    public void Accept_ThrowsArgumentNullException_BeforeCallingHook_WhenVisitorIsNull()
    {
        var element = new ProbeElement();
        IVisitable<IElementVisitor> visitable = element;

        Assert.Throws<ArgumentNullException>("visitor", () => visitable.Accept(null!));

        Assert.Equal(0, element.AcceptCount);
        Assert.Null(element.LastVisitor);
    }

    /// <summary>
    /// Verifies that the hook receives the original visitor exactly once.
    /// </summary>
    [Fact]
    public void Accept_PassesOriginalVisitor_ToHookExactlyOnce()
    {
        var element = new ProbeElement();
        var visitor = new TrackingVisitor();

        element.Accept(visitor);

        Assert.Equal(1, element.AcceptCount);
        Assert.Same(visitor, element.LastVisitor);
    }

    /// <summary>
    /// Verifies concrete overload selection when clients know only the shared element and visitor contracts.
    /// </summary>
    [Fact]
    public void Accept_DispatchesToConcreteOverloads_ThroughSharedElementContract()
    {
        var number = new NumberElement(7);
        var text = new TextElement("hello");
        IVisitable<IElementVisitor>[] elements = [number, text, number];
        var visitor = new TrackingVisitor();

        foreach (var element in elements)
        {
            element.Accept(visitor);
        }

        Assert.Equal(new[] { "number", "text", "number" }, visitor.Operations);
        Assert.Collection(visitor.Elements,
            element => Assert.Same(number, element),
            element => Assert.Same(text, element),
            element => Assert.Same(number, element));
    }

    /// <summary>
    /// Verifies that different visitors add independent operations without changing the elements.
    /// </summary>
    [Fact]
    public void Accept_SupportsDifferentOperations_OnTheSameElements()
    {
        Element[] elements = [new NumberElement(7), new TextElement("hello")];
        var tracking = new TrackingVisitor();
        var total = new TotalVisitor();

        foreach (var element in elements)
        {
            element.Accept(tracking);
            element.Accept(total);
        }

        Assert.Equal(new[] { "number", "text" }, tracking.Operations);
        Assert.Equal(12, total.Total);
        Assert.Equal(7, Assert.IsType<NumberElement>(elements[0]).Value);
        Assert.Equal("hello", Assert.IsType<TextElement>(elements[1]).Text);
    }

    /// <summary>
    /// Verifies that an element may be revisited and a stateful visitor may accumulate results.
    /// </summary>
    [Fact]
    public void Accept_CanRepeat_WithTheSameVisitor()
    {
        var element = new NumberElement(3);
        var visitor = new TotalVisitor();

        element.Accept(visitor);
        element.Accept(visitor);

        Assert.Equal(6, visitor.Total);
    }

    /// <summary>
    /// Verifies that elements neither cache a visitor nor share results between visitor instances.
    /// </summary>
    [Fact]
    public void Accept_KeepsDifferentVisitorInstancesIndependent()
    {
        var element = new NumberElement(3);
        var first = new TotalVisitor();
        var second = new TotalVisitor();

        element.Accept(first);
        element.Accept(first);
        element.Accept(second);

        Assert.Equal(6, first.Total);
        Assert.Equal(3, second.Total);
    }

    /// <summary>
    /// Verifies that the element base delegates dispatch policy to its hook instead of invoking extra operations.
    /// </summary>
    [Fact]
    public void Accept_DoesNotInvokeVisitorOutsideTheHook()
    {
        var element = new ProbeElement();
        var visitor = new TrackingVisitor();

        element.Accept(visitor);

        Assert.Equal(1, element.AcceptCount);
        Assert.Empty(visitor.Elements);
        Assert.Empty(visitor.Operations);
    }

    /// <summary>
    /// Verifies that hook exceptions propagate unchanged and do not disable later acceptance.
    /// </summary>
    [Fact]
    public void Accept_PropagatesOriginalHookException_AndAllowsRetry()
    {
        var expected = new InvalidOperationException("Dispatch failed.");
        var shouldThrow = true;
        var element = new ProbeElement(_ =>
        {
            if (shouldThrow)
            {
                throw expected;
            }
        });
        var visitor = new TrackingVisitor();

        var actual = Assert.Throws<InvalidOperationException>(() => element.Accept(visitor));
        shouldThrow = false;
        element.Accept(visitor);

        Assert.Same(expected, actual);
        Assert.Equal(2, element.AcceptCount);
        Assert.Same(visitor, element.LastVisitor);
    }

    /// <summary>
    /// Verifies that visitor failures are not wrapped or rolled back and do not prevent another visit.
    /// </summary>
    [Fact]
    public void Accept_PropagatesOriginalVisitorException_WithoutRollingBackEffects()
    {
        var expected = new InvalidOperationException("Visit failed.");
        var calls = 0;
        var visitor = new CallbackVisitor(_ =>
        {
            calls++;
            if (calls == 1)
            {
                throw expected;
            }
        });
        var element = new NumberElement(1);

        var actual = Assert.Throws<InvalidOperationException>(() => element.Accept(visitor));
        Assert.Equal(1, calls);

        element.Accept(visitor);

        Assert.Same(expected, actual);
        Assert.Equal(2, calls);
    }

    /// <summary>
    /// Verifies that an operation runs to completion before acceptance returns.
    /// </summary>
    [Fact]
    public void Accept_InvokesVisitorSynchronously()
    {
        var events = new List<string> { "before" };
        var visitor = new CallbackVisitor(_ => events.Add("visit"));

        new TextElement("text").Accept(visitor);
        events.Add("after");

        Assert.Equal(new[] { "before", "visit", "after" }, events);
    }

    /// <summary>
    /// Verifies that visitors accepting a broader element type satisfy a narrower visitor contract.
    /// </summary>
    [Fact]
    public void IVisitor_SupportsContravariantElementTypes()
    {
        var visitor = new ObjectVisitor();
        IVisitor<NumberElement> numberVisitor = visitor;
        var element = new NumberElement(1);

        numberVisitor.Visit(element);

        Assert.Same(element, Assert.Single(visitor.Elements));
    }

    /// <summary>
    /// Verifies that an element accepting the domain interface also accepts a concrete visitor through variance.
    /// </summary>
    [Fact]
    public void IVisitable_SupportsContravariantVisitorTypes()
    {
        IVisitable<IElementVisitor> element = new NumberElement(1);
        IVisitable<TrackingVisitor> specialized = element;
        var visitor = new TrackingVisitor();

        specialized.Accept(visitor);

        Assert.Equal(new[] { "number" }, visitor.Operations);
    }

    /// <summary>
    /// Verifies that elements can implement the acceptance contract without inheriting the base class.
    /// </summary>
    [Fact]
    public void IVisitable_CanBeImplementedDirectly()
    {
        var element = new DirectElement();
        IVisitable<IVisitor<DirectElement>> visitable = element;
        var visitor = new ObjectVisitor();

        Assert.Throws<ArgumentNullException>("visitor", () => visitable.Accept(null!));
        visitable.Accept(visitor);

        Assert.Same(element, Assert.Single(visitor.Elements));
    }

    private interface IElementVisitor : IVisitor<NumberElement>, IVisitor<TextElement>
    {
    }

    private abstract class Element : Visitable<IElementVisitor>
    {
    }

    private sealed class NumberElement : Element
    {
        public NumberElement(int value)
        {
            Value = value;
        }

        public int Value { get; }

        protected override void OnAccept(IElementVisitor visitor)
        {
            visitor.Visit(this);
        }
    }

    private sealed class TextElement : Element
    {
        public TextElement(string text)
        {
            Text = text;
        }

        public string Text { get; }

        protected override void OnAccept(IElementVisitor visitor)
        {
            visitor.Visit(this);
        }
    }

    private sealed class ProbeElement : Visitable<IElementVisitor>
    {
        private readonly Action<IElementVisitor>? _onAccept;

        public ProbeElement(Action<IElementVisitor>? onAccept = null)
        {
            _onAccept = onAccept;
        }

        public int AcceptCount { get; private set; }

        public IElementVisitor? LastVisitor { get; private set; }

        protected override void OnAccept(IElementVisitor visitor)
        {
            AcceptCount++;
            LastVisitor = visitor;
            _onAccept?.Invoke(visitor);
        }
    }

    private sealed class TrackingVisitor : IElementVisitor
    {
        public List<Element> Elements { get; } = [];

        public List<string> Operations { get; } = [];

        public void Visit(NumberElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            Elements.Add(element);
            Operations.Add("number");
        }

        public void Visit(TextElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            Elements.Add(element);
            Operations.Add("text");
        }
    }

    private sealed class TotalVisitor : IElementVisitor
    {
        public int Total { get; private set; }

        public void Visit(NumberElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            Total += element.Value;
        }

        public void Visit(TextElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            Total += element.Text.Length;
        }
    }

    private sealed class CallbackVisitor : IElementVisitor
    {
        private readonly Action<Element> _callback;

        public CallbackVisitor(Action<Element> callback)
        {
            _callback = callback;
        }

        public void Visit(NumberElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            _callback(element);
        }

        public void Visit(TextElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            _callback(element);
        }
    }

    private sealed class ObjectVisitor : IVisitor<object>
    {
        public List<object> Elements { get; } = [];

        public void Visit(object element)
        {
            ArgumentNullException.ThrowIfNull(element);
            Elements.Add(element);
        }
    }

    private sealed class DirectElement : IVisitable<IVisitor<DirectElement>>
    {
        public void Accept(IVisitor<DirectElement> visitor)
        {
            ArgumentNullException.ThrowIfNull(visitor);
            visitor.Visit(this);
        }
    }
}
