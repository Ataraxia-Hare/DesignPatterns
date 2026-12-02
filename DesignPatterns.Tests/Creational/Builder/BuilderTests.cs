using DesignPatterns.Creational;

namespace DesignPatterns.Tests.Creational;

/// <summary>
/// Tests for <see cref="Builder{TProduct}"/>.
/// </summary>
/// <remarks>
/// Builder state lives in the builder instance, so every test creates its own builder and remains independent of test
/// execution order. The fixtures cover both ways of holding the parts: <c>DocumentBuilder</c> and
/// <c>ReportBuilder</c> modify the product under construction, while <c>GreetingBuilder</c> keeps the parts in its own
/// fields and assembles an immutable product. <see cref="Builder{TProduct}"/> makes no thread-safety guarantees, so no
/// concurrent scenarios are covered here.
/// </remarks>
public class BuilderTests
{
    /// <summary>
    /// Verifies that the product is created lazily by the first step rather than eagerly with the builder.
    /// </summary>
    [Fact]
    public void Product_IsCreatedLazily_OnFirstStep()
    {
        var builder = new DocumentBuilder();

        Assert.Equal(0, builder.CreateProductCalls);

        builder.AddPart("a");

        Assert.Equal(1, builder.CreateProductCalls);
    }

    /// <summary>
    /// Verifies that all steps of one product work on the same product instead of creating it again.
    /// </summary>
    [Fact]
    public void Product_IsCreatedOnce_ForAllStepsOfOneProduct()
    {
        var builder = new DocumentBuilder();

        builder.AddPart("a").AddPart("b").AddPart("c");

        Assert.Equal(1, builder.CreateProductCalls);
    }

    /// <summary>
    /// Verifies that <c>Build</c> returns the product with the parts supplied by the steps.
    /// </summary>
    [Fact]
    public void Build_ReturnsProduct_WithSuppliedParts()
    {
        var document = new DocumentBuilder().AddPart("a").AddPart("b").Build();

        Assert.Equal(new[] { "a", "b" }, document.Parts);
    }

    /// <summary>
    /// Verifies that building without any step creates a default product rather than failing.
    /// </summary>
    [Fact]
    public void Build_CreatesDefaultProduct_WhenNoStepWasCalled()
    {
        var builder = new DocumentBuilder();

        var document = builder.Build();

        Assert.Empty(document.Parts);
        Assert.Equal(1, builder.CreateProductCalls);
    }

    /// <summary>
    /// Verifies that the hooks run in life-cycle order: the product is created, validated and finalized, and only
    /// then is the builder reset.
    /// </summary>
    [Fact]
    public void Build_RunsHooks_InLifeCycleOrder()
    {
        var builder = new DocumentBuilder();

        builder.AddPart("a").Build();

        Assert.Equal(new[] { "CreateProduct", "OnBuild", "OnReset" }, builder.Calls);
    }

    /// <summary>
    /// Verifies that <c>OnBuild</c> receives the product under construction, even if no step has created it yet, so the
    /// hook finalizes the very product that is returned to the caller.
    /// </summary>
    [Fact]
    public void OnBuild_ReceivesProductUnderConstruction_BeforeItIsReturned()
    {
        var builder = new DocumentBuilder();

        var document = builder.Build();

        Assert.True(builder.OnBuildReceivedCurrentProduct);
        Assert.True(document.IsSealed);
    }

    /// <summary>
    /// Verifies that a reused builder starts from scratch: the next product is a new instance that holds none of the
    /// parts of the previous one.
    /// </summary>
    [Fact]
    public void Build_StartsFromScratch_WhenBuilderIsReused()
    {
        var builder = new DocumentBuilder();

        var first = builder.AddPart("a").Build();
        var second = builder.AddPart("b").Build();

        Assert.NotSame(first, second);
        Assert.Equal(new[] { "a" }, first.Parts);
        Assert.Equal(new[] { "b" }, second.Parts);
        Assert.Equal(2, builder.CreateProductCalls);
    }

    /// <summary>
    /// Verifies that a product rejected by <c>OnBuild</c> is not lost: the failure surfaces to the caller, the builder
    /// keeps the parts and the product under construction, and the product can be completed and built afterwards.
    /// </summary>
    [Fact]
    public void Build_KeepsParts_WhenOnBuildRejectsProduct()
    {
        var builder = new ReportBuilder().AddLine("first");

        Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Equal(0, builder.ResetCalls);

        var report = builder.WithTitle("Title").Build();

        Assert.Equal("Title", report.Title);
        Assert.Equal(new[] { "first" }, report.Lines);
        Assert.Equal(1, builder.ProductsCreated);
        Assert.Equal(1, builder.ResetCalls);
    }

    /// <summary>
    /// Verifies that <c>Reset</c> discards the product under construction, so the next product is created from
    /// scratch and the discarded parts do not leak into it.
    /// </summary>
    [Fact]
    public void Reset_DiscardsProductUnderConstruction()
    {
        var builder = new DocumentBuilder();
        builder.AddPart("discarded");

        builder.Reset();
        var document = builder.AddPart("kept").Build();

        Assert.Equal(new[] { "kept" }, document.Parts);
        Assert.Equal(
            new[] { "CreateProduct", "OnReset", "CreateProduct", "OnBuild", "OnReset" },
            builder.Calls);
    }

    /// <summary>
    /// Verifies that <c>Reset</c> on a builder without a product under construction does not create one.
    /// </summary>
    [Fact]
    public void Reset_DoesNotCreateProduct_WhenNothingWasSupplied()
    {
        var builder = new DocumentBuilder();

        builder.Reset();

        Assert.Equal(new[] { "OnReset" }, builder.Calls);
    }

    /// <summary>
    /// Verifies that a builder that keeps the parts in its own fields assembles the product from them when the
    /// product is built.
    /// </summary>
    [Fact]
    public void Build_AssemblesProduct_FromBuilderFields()
    {
        var greeting = new GreetingBuilder().WithSalutation("Hi").WithName("Ann").Build();

        Assert.Equal("Hi, Ann!", greeting.Text);
    }

    /// <summary>
    /// Verifies that the builder fields are cleared once the product is built, so the next product does not inherit
    /// the parts of the previous one.
    /// </summary>
    [Fact]
    public void Build_ClearsBuilderFields_OnSuccess()
    {
        var builder = new GreetingBuilder().WithSalutation("Hi").WithName("Ann");

        builder.Build();

        Assert.False(builder.HasParts);
        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    /// <summary>
    /// Verifies that parts which are not enough to create the product are rejected by <c>CreateProduct</c> without
    /// being lost, so the missing parts can be supplied and the product can be built afterwards.
    /// </summary>
    [Fact]
    public void Build_KeepsParts_WhenCreateProductRejectsIncompleteParts()
    {
        var builder = new GreetingBuilder().WithSalutation("Hi");

        Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.True(builder.HasParts);

        var greeting = builder.WithName("Ann").Build();

        Assert.Equal("Hi, Ann!", greeting.Text);
    }

    /// <summary>
    /// Verifies that a product rejected by <c>OnBuild</c> is not cached: after the parts are corrected, a fresh
    /// product is assembled from them instead of the rejected one being returned again.
    /// </summary>
    [Fact]
    public void Build_CreatesFreshProduct_AfterOnBuildRejectedPreviousOne()
    {
        var builder = new GreetingBuilder().WithName("Bartholomew the Third of Aragon");

        Assert.Throws<InvalidOperationException>(() => builder.Build());

        var greeting = builder.WithName("Ann").Build();

        Assert.Equal("Hello, Ann!", greeting.Text);
        Assert.Equal(2, builder.ProductsCreated);
    }

    /// <summary>
    /// Verifies that <c>Reset</c> gives the derived class the chance to discard the parts it keeps in its own fields.
    /// </summary>
    [Fact]
    public void Reset_DiscardsBuilderFields_ThroughOnReset()
    {
        var builder = new GreetingBuilder().WithSalutation("Hi").WithName("Ann");

        builder.Reset();

        Assert.False(builder.HasParts);
        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    /// <summary>
    /// Verifies that separate builders keep separate state, so products under construction never interfere.
    /// </summary>
    [Fact]
    public void Build_DoesNotShareState_BetweenBuilders()
    {
        var first = new DocumentBuilder();
        var second = new DocumentBuilder();
        first.AddPart("a");
        second.AddPart("b");

        var firstDocument = first.Build();
        var secondDocument = second.Build();

        Assert.Equal(new[] { "a" }, firstDocument.Parts);
        Assert.Equal(new[] { "b" }, secondDocument.Parts);
    }

    /// <summary>
    /// Verifies that a factory method which returns <see langword="null"/> is reported when the product is built,
    /// naming the offending builder.
    /// </summary>
    [Fact]
    public void Build_Throws_WhenFactoryMethodReturnsNull()
    {
        var builder = new NullProductBuilder();

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Contains(nameof(NullProductBuilder), exception.Message);
    }

    /// <summary>
    /// Verifies that a factory method which returns <see langword="null"/> is also reported when a step needs the
    /// product under construction.
    /// </summary>
    [Fact]
    public void Product_Throws_WhenFactoryMethodReturnsNull()
    {
        var builder = new NullProductBuilder();

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Peek());

        Assert.Contains(nameof(NullProductBuilder), exception.Message);
    }

    /// <summary>
    /// Verifies that a builder can be used as a builder of a more general product through the covariant interface.
    /// </summary>
    [Fact]
    public void Build_ReturnsProduct_ThroughCovariantInterface()
    {
        IBuilder<object> builder = new DocumentBuilder().AddPart("x");

        var product = builder.Build();

        Assert.IsType<Document>(product);
    }

    private sealed class Document
    {
        public List<string> Parts { get; } = [];

        public bool IsSealed { get; set; }
    }

    private sealed class DocumentBuilder : Builder<Document>
    {
        public List<string> Calls { get; } = [];

        public bool OnBuildReceivedCurrentProduct { get; private set; }

        public int CreateProductCalls
        {
            get { return Calls.Count(call => call == "CreateProduct"); }
        }

        public DocumentBuilder AddPart(string part)
        {
            Product.Parts.Add(part);
            return this;
        }

        protected override Document CreateProduct()
        {
            Calls.Add("CreateProduct");
            return new Document();
        }

        protected override void OnBuild(Document product)
        {
            Calls.Add("OnBuild");
            OnBuildReceivedCurrentProduct = ReferenceEquals(product, Product);
            product.IsSealed = true;
        }

        protected override void OnReset()
        {
            Calls.Add("OnReset");
        }
    }

    private sealed class Report
    {
        public string? Title { get; set; }

        public List<string> Lines { get; } = [];
    }

    private sealed class ReportBuilder : Builder<Report>
    {
        public int ProductsCreated { get; private set; }

        public int ResetCalls { get; private set; }

        public ReportBuilder WithTitle(string title)
        {
            Product.Title = title;
            return this;
        }

        public ReportBuilder AddLine(string line)
        {
            Product.Lines.Add(line);
            return this;
        }

        protected override Report CreateProduct()
        {
            ProductsCreated++;
            return new Report();
        }

        protected override void OnBuild(Report product)
        {
            if (product.Title == null)
            {
                throw new InvalidOperationException("A report needs a title.");
            }
        }

        protected override void OnReset()
        {
            ResetCalls++;
        }
    }

    private sealed class Greeting
    {
        public Greeting(string text)
        {
            Text = text;
        }

        public string Text { get; }
    }

    private sealed class GreetingBuilder : Builder<Greeting>
    {
        private const int MaxLength = 20;
        private string? _name;

        private string? _salutation;

        public int ProductsCreated { get; private set; }

        public bool HasParts
        {
            get { return _salutation != null || _name != null; }
        }

        public GreetingBuilder WithSalutation(string salutation)
        {
            _salutation = salutation;
            return this;
        }

        public GreetingBuilder WithName(string name)
        {
            _name = name;
            return this;
        }

        protected override Greeting CreateProduct()
        {
            if (_name == null)
            {
                throw new InvalidOperationException("A greeting needs a name.");
            }

            ProductsCreated++;
            return new Greeting($"{_salutation ?? "Hello"}, {_name}!");
        }

        protected override void OnBuild(Greeting product)
        {
            if (product.Text.Length > MaxLength)
            {
                throw new InvalidOperationException("The greeting is too long.");
            }
        }

        protected override void OnReset()
        {
            _salutation = null;
            _name = null;
        }
    }

    private sealed class NullProductBuilder : Builder<object>
    {
        public object Peek()
        {
            return Product;
        }

        protected override object CreateProduct()
        {
            return null!;
        }
    }
}
