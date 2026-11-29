using DesignPatterns.Creational;

namespace DesignPatterns.Tests.Creational;

/// <summary>
/// Tests for <see cref="Creator{TProduct}"/>.
/// </summary>
/// <remarks>
/// <see cref="Creator{TProduct}"/> holds no state, so every test uses its own creator instance to remain independent
/// of test execution order. Thread safety depends on the factory method of the derived class, so no concurrent
/// scenarios are covered here.
/// </remarks>
public class CreatorTests
{
    /// <summary>
    /// Verifies that the factory method is not called until a product is requested and is then called once for every
    /// <c>Create</c> call.
    /// </summary>
    [Fact]
    public void Create_InvokesFactoryMethod_OnEveryCall()
    {
        var creator = new CountingCreator();
        Assert.Equal(0, creator.FactoryCalls);

        creator.Create();
        Assert.Equal(1, creator.FactoryCalls);

        creator.Create();
        Assert.Equal(2, creator.FactoryCalls);
    }

    /// <summary>
    /// Verifies that <c>Create</c> returns the product of the factory method as is, without wrapping or copying it.
    /// </summary>
    [Fact]
    public void Create_ReturnsProduct_CreatedByFactoryMethod()
    {
        var expected = new FirstProduct();
        var creator = new FixedProductCreator(expected);

        Assert.Same(expected, creator.Create());
        Assert.Same(expected, creator.Create());
    }

    /// <summary>
    /// Verifies that products are not cached: when the factory method instantiates a new product every time, every
    /// call returns a distinct one.
    /// </summary>
    [Fact]
    public void Create_ReturnsDistinctProducts_WhenFactoryMethodInstantiatesEveryTime()
    {
        var creator = new FirstProductCreator();

        var first = creator.Create();
        var second = creator.Create();

        Assert.NotSame(first, second);
    }

    /// <summary>
    /// Verifies that the derived creator decides which concrete product is instantiated, even when the creators are
    /// used through the base type.
    /// </summary>
    [Fact]
    public void Create_ReturnsConcreteProduct_ChosenByDerivedCreator()
    {
        Creator<Product> first = new FirstProductCreator();
        Creator<Product> second = new SecondProductCreator();

        Assert.IsType<FirstProduct>(first.Create());
        Assert.IsType<SecondProduct>(second.Create());
    }

    /// <summary>
    /// Verifies that <c>OnCreate</c> runs after the factory method and receives the product that it returned.
    /// </summary>
    [Fact]
    public void OnCreate_RunsAfterFactoryMethod_WithCreatedProduct()
    {
        var creator = new RecordingCreator();

        var product = creator.Create();

        Assert.Equal(new[] { "CreateProduct", "OnCreate" }, creator.Events);
        Assert.Same(product, creator.ProductSeenByOnCreate);
    }

    /// <summary>
    /// Verifies that <c>OnCreate</c> can initialize the product before it is returned to the caller.
    /// </summary>
    [Fact]
    public void OnCreate_InitializesProduct_BeforeItIsReturned()
    {
        var creator = new RecordingCreator();

        var product = creator.Create();

        Assert.True(product.IsInitialized);
    }

    /// <summary>
    /// Verifies that <c>OnCreate</c> is invoked exactly once for every created product.
    /// </summary>
    [Fact]
    public void OnCreate_IsInvokedOnce_ForEveryProduct()
    {
        var creator = new CountingCreator();

        for (var i = 0; i < 3; i++)
        {
            creator.Create();
        }

        Assert.Equal(3, creator.OnCreateCalls);
    }

    /// <summary>
    /// Verifies that a factory method returning <see langword="null"/> is reported as an
    /// <see cref="InvalidOperationException"/> that names the creator, and that <c>OnCreate</c> is not called.
    /// </summary>
    [Fact]
    public void Create_Throws_WhenFactoryMethodReturnsNull()
    {
        var creator = new NullProductCreator();

        var exception = Assert.Throws<InvalidOperationException>(() => creator.Create());

        Assert.Contains(nameof(NullProductCreator), exception.Message);
        Assert.Contains("CreateProduct", exception.Message);
        Assert.Equal(0, creator.OnCreateCalls);
    }

    /// <summary>
    /// Verifies that an exception thrown by the factory method reaches the caller unchanged and that <c>OnCreate</c>
    /// is not called.
    /// </summary>
    [Fact]
    public void Create_PropagatesException_FromFactoryMethod()
    {
        var failure = new NotSupportedException("The factory method failed.");
        var creator = new FailingCreator(failure);

        var exception = Assert.Throws<NotSupportedException>(() => creator.Create());

        Assert.Same(failure, exception);
        Assert.Equal(0, creator.OnCreateCalls);
    }

    /// <summary>
    /// Verifies that a failure in <c>OnCreate</c> surfaces to the caller, discards the product and makes the next
    /// <c>Create</c> call start over with the factory method.
    /// </summary>
    [Fact]
    public void Create_RetriesFactoryMethod_WhenOnCreateFails()
    {
        var creator = new FlakyCreator();

        Assert.Throws<InvalidOperationException>(() => creator.Create());

        var product = creator.Create();

        Assert.Equal(2, creator.CreatedProducts.Count);
        Assert.NotSame(creator.CreatedProducts[0], product);
        Assert.Same(creator.CreatedProducts[1], product);
        Assert.Equal(2, creator.OnCreateCalls);
        Assert.True(product.IsInitialized);
    }

    private abstract class Product
    {
        public bool IsInitialized { get; set; }
    }

    private sealed class FirstProduct : Product
    {
    }

    private sealed class SecondProduct : Product
    {
    }

    private sealed class FirstProductCreator : Creator<Product>
    {
        protected override Product CreateProduct()
        {
            return new FirstProduct();
        }
    }

    private sealed class SecondProductCreator : Creator<Product>
    {
        protected override Product CreateProduct()
        {
            return new SecondProduct();
        }
    }

    private sealed class FixedProductCreator : Creator<Product>
    {
        private readonly Product _product;

        public FixedProductCreator(Product product)
        {
            _product = product;
        }

        protected override Product CreateProduct()
        {
            return _product;
        }
    }

    private sealed class CountingCreator : Creator<Product>
    {
        public int FactoryCalls { get; private set; }

        public int OnCreateCalls { get; private set; }

        protected override Product CreateProduct()
        {
            FactoryCalls++;
            return new FirstProduct();
        }

        protected override void OnCreate(Product product)
        {
            OnCreateCalls++;
        }
    }

    private sealed class RecordingCreator : Creator<Product>
    {
        public List<string> Events { get; } = new();

        public Product? ProductSeenByOnCreate { get; private set; }

        protected override Product CreateProduct()
        {
            Events.Add(nameof(CreateProduct));
            return new FirstProduct();
        }

        protected override void OnCreate(Product product)
        {
            Events.Add(nameof(OnCreate));
            ProductSeenByOnCreate = product;
            product.IsInitialized = true;
        }
    }

    private sealed class NullProductCreator : Creator<Product>
    {
        public int OnCreateCalls { get; private set; }

        protected override Product CreateProduct()
        {
            return null!;
        }

        protected override void OnCreate(Product product)
        {
            OnCreateCalls++;
        }
    }

    private sealed class FailingCreator : Creator<Product>
    {
        private readonly Exception _failure;

        public FailingCreator(Exception failure)
        {
            _failure = failure;
        }

        public int OnCreateCalls { get; private set; }

        protected override Product CreateProduct()
        {
            throw _failure;
        }

        protected override void OnCreate(Product product)
        {
            OnCreateCalls++;
        }
    }

    private sealed class FlakyCreator : Creator<Product>
    {
        public List<Product> CreatedProducts { get; } = new();

        public int OnCreateCalls { get; private set; }

        protected override Product CreateProduct()
        {
            var product = new FirstProduct();
            CreatedProducts.Add(product);
            return product;
        }

        protected override void OnCreate(Product product)
        {
            // Only the first initialization attempt fails.
            if (++OnCreateCalls == 1)
            {
                throw new InvalidOperationException("Initialization failed.");
            }

            product.IsInitialized = true;
        }
    }
}
