using System.Collections.Concurrent;
using DesignPatterns.Creational;

namespace DesignPatterns.Tests.Creational;

/// <summary>
/// Tests for <see cref="AbstractFactory"/>.
/// </summary>
/// <remarks>
/// Every test builds its own factory instances, so the tests are independent of each other and of the execution order.
/// </remarks>
public class AbstractFactoryTests
{
    private const int ConcurrentThreadCount = 16;
    private const int CallsPerThread = 50;

    /// <summary>
    /// Verifies that client code written against <see cref="AbstractFactory"/> receives a consistent product family from
    /// whichever concrete factory it is given, including products that are assembled from other products.
    /// </summary>
    [Fact]
    public void Create_ReturnsProductsOfASingleFamily_ForEachConcreteFactory()
    {
        Assert.All(CreateAllProducts(new LightFactory()), family => Assert.Equal("light", family));
        Assert.All(CreateAllProducts(new DarkFactory()), family => Assert.Equal("dark", family));
    }

    /// <summary>
    /// Verifies that the registered creator is returned as the requested abstract type and that the concrete product
    /// type is chosen by the factory.
    /// </summary>
    [Fact]
    public void Create_ReturnsConcreteProduct_ThroughTheAbstractType()
    {
        AbstractFactory factory = new LightFactory();

        var button = factory.Create<IButton>();

        Assert.IsType<Button>(button);
    }

    /// <summary>
    /// Verifies that every call produces a new product because the creator runs once per call.
    /// </summary>
    [Fact]
    public void Create_ReturnsNewProduct_OnEveryCall()
    {
        var factory = new LightFactory();

        var first = factory.Create<IButton>();
        var second = factory.Create<IButton>();

        Assert.NotSame(first, second);
    }

    /// <summary>
    /// Verifies that registering a creator does not run it and that it runs exactly once per requested product.
    /// </summary>
    [Fact]
    public void Create_InvokesCreatorOncePerCall_ButNotAtRegistration()
    {
        var factory = new CountingFactory();

        Assert.Equal(0, factory.CreatorCalls);

        _ = factory.Create<IButton>();
        _ = factory.Create<IButton>();
        _ = factory.Create<IButton>();

        Assert.Equal(3, factory.CreatorCalls);
    }

    /// <summary>
    /// Verifies that asking for a product the factory does not support fails with a descriptive exception.
    /// </summary>
    [Fact]
    public void Create_Throws_WhenNoCreatorIsRegistered()
    {
        var factory = new CountingFactory();

        var exception = Assert.Throws<InvalidOperationException>(() => factory.Create<ICheckbox>());

        Assert.Contains(typeof(CountingFactory).ToString(), exception.Message);
        Assert.Contains(typeof(ICheckbox).ToString(), exception.Message);
    }

    /// <summary>
    /// Verifies that a creator that returns <see langword="null"/> is reported instead of leaking a null product.
    /// </summary>
    [Fact]
    public void Create_Throws_WhenCreatorReturnsNull()
    {
        var factory = new NullProductFactory();

        var exception = Assert.Throws<InvalidOperationException>(() => factory.Create<IButton>());

        Assert.Contains(typeof(IButton).ToString(), exception.Message);
    }

    /// <summary>
    /// Verifies that an exception thrown by a creator reaches the caller unchanged.
    /// </summary>
    [Fact]
    public void Create_PropagatesException_ThrownByCreator()
    {
        var factory = new FailingFactory();

        var exception = Assert.Throws<NotSupportedException>(() => factory.Create<IButton>());

        Assert.Equal(FailingFactory.FailureMessage, exception.Message);
    }

    /// <summary>
    /// Verifies that products are looked up by exactly the type they were registered under.
    /// </summary>
    [Fact]
    public void Create_MatchesProductTypeExactly()
    {
        var factory = new ConcreteKeyFactory();

        Assert.IsType<Button>(factory.Create<Button>());
        Assert.Throws<InvalidOperationException>(() => factory.Create<IButton>());
    }

    /// <summary>
    /// Verifies that <see cref="AbstractFactory.CanCreate{TProduct}"/> reports exactly the registered product types.
    /// </summary>
    [Fact]
    public void CanCreate_ReportsWhetherCreatorIsRegistered()
    {
        var factory = new CountingFactory();

        Assert.True(factory.CanCreate<IButton>());
        Assert.False(factory.CanCreate<ICheckbox>());
        Assert.False(factory.CanCreate<Button>());
    }

    /// <summary>
    /// Verifies that registering a <see langword="null"/> creator is rejected immediately.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenCreatorIsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new NullCreatorFactory());

        Assert.Equal("creator", exception.ParamName);
    }

    /// <summary>
    /// Verifies that a product type cannot be registered twice for the same factory.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenProductTypeIsAlreadyRegistered()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => new DuplicateRegistrationFactory());

        Assert.Contains(typeof(IButton).ToString(), exception.Message);
    }

    /// <summary>
    /// Verifies that factory instances do not share registrations or state, even when they have the same type.
    /// </summary>
    [Fact]
    public void Create_IsIndependent_PerFactoryInstance()
    {
        var first = new CountingFactory();
        var second = new CountingFactory();

        _ = first.Create<IButton>();
        _ = first.Create<IButton>();
        _ = second.Create<IButton>();

        Assert.Equal(2, first.CreatorCalls);
        Assert.Equal(1, second.CreatorCalls);
    }

    /// <summary>
    /// Verifies that a fully registered factory can be shared by many threads that create products at the same time.
    /// </summary>
    [Fact]
    public void Create_ReturnsConsistentProducts_WhenCalledConcurrently()
    {
        var factory = new LightFactory();
        var dialogs = new IDialog[ConcurrentThreadCount * CallsPerThread];
        var failures = new ConcurrentQueue<Exception>();
        using var startSignal = new Barrier(ConcurrentThreadCount);

        var threads = Enumerable.Range(0, ConcurrentThreadCount)
            .Select(index => new Thread(() =>
            {
                startSignal.SignalAndWait();

                try
                {
                    for (var call = 0; call < CallsPerThread; call++)
                    {
                        dialogs[(index * CallsPerThread) + call] = factory.Create<IDialog>();
                    }
                }
                catch (Exception exception)
                {
                    failures.Enqueue(exception);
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

        Assert.Empty(failures);
        Assert.All(dialogs, dialog => Assert.Equal("light", dialog.ConfirmButton.Family));
        Assert.Equal(dialogs.Length, dialogs.Distinct().Count());
    }

    private static string[] CreateAllProducts(AbstractFactory factory)
    {
        var dialog = factory.Create<IDialog>();

        return
        [
            factory.Create<IButton>().Family,
            factory.Create<ICheckbox>().Family,
            dialog.Family,
            dialog.ConfirmButton.Family
        ];
    }

    private interface IButton
    {
        string Family { get; }
    }

    private interface ICheckbox
    {
        string Family { get; }
    }

    private interface IDialog
    {
        string Family { get; }

        IButton ConfirmButton { get; }
    }

    private sealed class Button : IButton
    {
        public Button(string family)
        {
            Family = family;
        }

        public string Family { get; }
    }

    private sealed class Checkbox : ICheckbox
    {
        public Checkbox(string family)
        {
            Family = family;
        }

        public string Family { get; }
    }

    private sealed class Dialog : IDialog
    {
        public Dialog(string family, IButton confirmButton)
        {
            Family = family;
            ConfirmButton = confirmButton;
        }

        public string Family { get; }

        public IButton ConfirmButton { get; }
    }

    private abstract class ThemeFactory : AbstractFactory
    {
        protected ThemeFactory(string family)
        {
            Register<IButton>(() => new Button(family));
            Register<ICheckbox>(() => new Checkbox(family));
            Register<IDialog>(() => new Dialog(family, Create<IButton>()));
        }
    }

    private sealed class LightFactory : ThemeFactory
    {
        public LightFactory()
            : base("light")
        {
        }
    }

    private sealed class DarkFactory : ThemeFactory
    {
        public DarkFactory()
            : base("dark")
        {
        }
    }

    private sealed class CountingFactory : AbstractFactory
    {
        private int _creatorCalls;

        public CountingFactory()
        {
            Register<IButton>(() =>
            {
                Interlocked.Increment(ref _creatorCalls);
                return new Button("counting");
            });
        }

        public int CreatorCalls
        {
            get { return Volatile.Read(ref _creatorCalls); }
        }
    }

    private sealed class NullProductFactory : AbstractFactory
    {
        public NullProductFactory()
        {
            Register<IButton>(() => null!);
        }
    }

    private sealed class FailingFactory : AbstractFactory
    {
        public const string FailureMessage = "Button creation failed.";

        public FailingFactory()
        {
            Register<IButton>(() => throw new NotSupportedException(FailureMessage));
        }
    }

    private sealed class ConcreteKeyFactory : AbstractFactory
    {
        public ConcreteKeyFactory()
        {
            // The type argument is inferred as Button, so the creator is registered under the concrete type.
            Register(() => new Button("concrete"));
        }
    }

    private sealed class NullCreatorFactory : AbstractFactory
    {
        public NullCreatorFactory()
        {
            Register<IButton>(null!);
        }
    }

    private sealed class DuplicateRegistrationFactory : AbstractFactory
    {
        public DuplicateRegistrationFactory()
        {
            Register<IButton>(() => new Button("first"));
            Register<IButton>(() => new Button("second"));
        }
    }
}
