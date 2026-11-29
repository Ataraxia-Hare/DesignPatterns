using DesignPatterns.Creational;

namespace DesignPatterns.Tests.Creational;

/// <summary>
/// Tests for <see cref="ParameterizedCreator{TParameter, TProduct}"/>.
/// </summary>
/// <remarks>
/// <see cref="ParameterizedCreator{TParameter, TProduct}"/> holds no state, so every test uses its own creator
/// instance to remain independent of test execution order. Thread safety depends on the factory method of the derived
/// class, so no concurrent scenarios are covered here.
/// </remarks>
public class ParameterizedCreatorTests
{
    /// <summary>
    /// Verifies that the parameter is passed to the factory method unchanged.
    /// </summary>
    [Fact]
    public void Create_PassesParameter_UnchangedToFactoryMethod()
    {
        var creator = new RecordingCreator();
        var parameter = new object();

        creator.Create(parameter);

        Assert.Same(parameter, Assert.Single(creator.ReceivedParameters));
    }

    /// <summary>
    /// Verifies that a <see langword="null"/> parameter is not rejected by the creator but passed on to the factory
    /// method, which decides what it means.
    /// </summary>
    [Fact]
    public void Create_PassesNullParameter_ToFactoryMethod()
    {
        var creator = new RecordingCreator();

        var product = creator.Create(null);

        Assert.NotNull(product);
        Assert.Null(Assert.Single(creator.ReceivedParameters));
    }

    /// <summary>
    /// Verifies that the derived creator selects the concrete product by parameter, even when it is used through the
    /// base type.
    /// </summary>
    [Fact]
    public void Create_ReturnsConcreteProduct_SelectedByParameter()
    {
        ParameterizedCreator<ProductKind, Product> creator = new KindCreator();

        Assert.IsType<FirstProduct>(creator.Create(ProductKind.First));
        Assert.IsType<SecondProduct>(creator.Create(ProductKind.Second));
    }

    /// <summary>
    /// Verifies that the factory method is invoked on every <c>Create</c> call: products are not cached, not even for
    /// a parameter that was already used.
    /// </summary>
    [Fact]
    public void Create_InvokesFactoryMethod_OnEveryCall()
    {
        var creator = new KindCreator();

        var first = creator.Create(ProductKind.First);
        var second = creator.Create(ProductKind.First);

        Assert.NotSame(first, second);
        Assert.Equal(new[] { ProductKind.First, ProductKind.First }, creator.ReceivedParameters);
    }

    /// <summary>
    /// Verifies that <c>OnCreate</c> runs after the factory method and receives the product that it returned.
    /// </summary>
    [Fact]
    public void OnCreate_RunsAfterFactoryMethod_WithCreatedProduct()
    {
        var creator = new RecordingCreator();

        var product = creator.Create(new object());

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

        var product = creator.Create(new object());

        Assert.True(product.IsInitialized);
    }

    /// <summary>
    /// Verifies that <c>OnCreate</c> is invoked exactly once for every created product.
    /// </summary>
    [Fact]
    public void OnCreate_IsInvokedOnce_ForEveryProduct()
    {
        var creator = new KindCreator();

        creator.Create(ProductKind.First);
        creator.Create(ProductKind.Second);
        creator.Create(ProductKind.First);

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

        var exception = Assert.Throws<InvalidOperationException>(() => creator.Create(ProductKind.First));

        Assert.Contains(nameof(NullProductCreator), exception.Message);
        Assert.Contains("CreateProduct", exception.Message);
        Assert.Equal(0, creator.OnCreateCalls);
    }

    /// <summary>
    /// Verifies that the exception thrown by the factory method for an unsupported parameter reaches the caller
    /// unchanged and that <c>OnCreate</c> is not called.
    /// </summary>
    [Fact]
    public void Create_PropagatesException_ForUnsupportedParameter()
    {
        var creator = new KindCreator();
        var unsupported = (ProductKind)42;

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => creator.Create(unsupported));

        Assert.Equal("kind", exception.ParamName);
        Assert.Equal(unsupported, exception.ActualValue);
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

        Assert.Throws<InvalidOperationException>(() => creator.Create(ProductKind.First));

        var product = creator.Create(ProductKind.First);

        Assert.Equal(new[] { ProductKind.First, ProductKind.First }, creator.ReceivedParameters);
        Assert.Equal(2, creator.CreatedProducts.Count);
        Assert.NotSame(creator.CreatedProducts[0], product);
        Assert.Same(creator.CreatedProducts[1], product);
        Assert.Equal(2, creator.OnCreateCalls);
        Assert.True(product.IsInitialized);
    }

    private enum ProductKind
    {
        First,
        Second,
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

    private sealed class KindCreator : ParameterizedCreator<ProductKind, Product>
    {
        public List<ProductKind> ReceivedParameters { get; } = new();

        public int OnCreateCalls { get; private set; }

        protected override Product CreateProduct(ProductKind kind)
        {
            ReceivedParameters.Add(kind);

            switch (kind)
            {
                case ProductKind.First:
                    return new FirstProduct();
                case ProductKind.Second:
                    return new SecondProduct();
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported product kind.");
            }
        }

        protected override void OnCreate(Product product)
        {
            OnCreateCalls++;
        }
    }

    private sealed class RecordingCreator : ParameterizedCreator<object?, Product>
    {
        public List<object?> ReceivedParameters { get; } = new();

        public List<string> Events { get; } = new();

        public Product? ProductSeenByOnCreate { get; private set; }

        protected override Product CreateProduct(object? parameter)
        {
            Events.Add(nameof(CreateProduct));
            ReceivedParameters.Add(parameter);
            return new FirstProduct();
        }

        protected override void OnCreate(Product product)
        {
            Events.Add(nameof(OnCreate));
            ProductSeenByOnCreate = product;
            product.IsInitialized = true;
        }
    }

    private sealed class NullProductCreator : ParameterizedCreator<ProductKind, Product>
    {
        public int OnCreateCalls { get; private set; }

        protected override Product CreateProduct(ProductKind kind)
        {
            return null!;
        }

        protected override void OnCreate(Product product)
        {
            OnCreateCalls++;
        }
    }

    private sealed class FlakyCreator : ParameterizedCreator<ProductKind, Product>
    {
        public List<ProductKind> ReceivedParameters { get; } = new();

        public List<Product> CreatedProducts { get; } = new();

        public int OnCreateCalls { get; private set; }

        protected override Product CreateProduct(ProductKind kind)
        {
            ReceivedParameters.Add(kind);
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
