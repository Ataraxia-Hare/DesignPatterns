using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class AbstractFactorySample
{
    public static void Run()
    {
        // The page only depends on AbstractFactory and on the abstract products; each factory decides the whole family.
        var themes = new AbstractFactory[] { new LightThemeFactory(), new DarkThemeFactory() };

        foreach (var theme in themes)
        {
            RenderPage(theme);
        }

        // A factory only creates the products that belong to its family.
        Console.WriteLine($"{themes[0].GetType().Name} can create ITooltip: {themes[0].CanCreate<ITooltip>()}");
    }

    private static void RenderPage(AbstractFactory factory)
    {
        Console.WriteLine($"Rendering the page with {factory.GetType().Name}:");
        Console.WriteLine($"  {factory.Create<IButton>().Render()}");
        Console.WriteLine($"  {factory.Create<IDialog>().Render()}");
    }

    private interface IButton
    {
        string Render();
    }

    private interface IDialog
    {
        string Render();
    }

    private interface ITooltip
    {
        string Render();
    }

    private sealed class LightButton : IButton
    {
        public string Render()
        {
            return "Light button";
        }
    }

    private sealed class LightDialog : IDialog
    {
        private readonly IButton _confirmButton;

        public LightDialog(IButton confirmButton)
        {
            _confirmButton = confirmButton;
        }

        public string Render()
        {
            return $"Light dialog, confirm button: {_confirmButton.Render()}";
        }
    }

    private sealed class DarkButton : IButton
    {
        public string Render()
        {
            return "Dark button";
        }
    }

    private sealed class DarkDialog : IDialog
    {
        private readonly IButton _confirmButton;

        public DarkDialog(IButton confirmButton)
        {
            _confirmButton = confirmButton;
        }

        public string Render()
        {
            return $"Dark dialog, confirm button: {_confirmButton.Render()}";
        }
    }

    private sealed class LightThemeFactory : AbstractFactory
    {
        public LightThemeFactory()
        {
            Register<IButton>(() => new LightButton());

            // The dialog asks the same factory for its button, so the products of one family always match.
            Register<IDialog>(() => new LightDialog(Create<IButton>()));
        }
    }

    private sealed class DarkThemeFactory : AbstractFactory
    {
        public DarkThemeFactory()
        {
            Register<IButton>(() => new DarkButton());
            Register<IDialog>(() => new DarkDialog(Create<IButton>()));
        }
    }
}
