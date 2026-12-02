using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class InterpreterSample
{
    public static void Run()
    {
        IExpression<IReadOnlyDictionary<string, int>, int> expression = new MultiplyExpression(
            new AddExpression(
                new VariableExpression("unitPrice"),
                new ConstantExpression<IReadOnlyDictionary<string, int>, int>(2)),
            new VariableExpression("quantity"));
        var context = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["unitPrice"] = 10,
            ["quantity"] = 3,
        };

        Console.WriteLine("-- Interpret (unitPrice + 2) * quantity --");
        Console.WriteLine($"unitPrice = 10, quantity = 3: {expression.Interpret(context)}");

        Console.WriteLine("-- Reuse the tree with updated bindings --");
        context["quantity"] = 5;
        Console.WriteLine($"unitPrice = 10, quantity = 5: {expression.Interpret(context)}");

        Console.WriteLine("-- Reuse the tree with an independent context --");
        var otherContext = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["unitPrice"] = 7,
            ["quantity"] = 2,
        };
        Console.WriteLine($"unitPrice = 7, quantity = 2: {expression.Interpret(otherContext)}");

        Console.WriteLine("-- Missing variables fail explicitly --");
        try
        {
            expression.Interpret(new Dictionary<string, int>(StringComparer.Ordinal) { ["unitPrice"] = 10 });
        }
        catch (KeyNotFoundException)
        {
            Console.WriteLine("Cannot interpret: quantity has no binding.");
        }
    }

    private sealed class VariableExpression : IExpression<IReadOnlyDictionary<string, int>, int>
    {
        private readonly string _name;

        public VariableExpression(string name)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            _name = name;
        }

        public int Interpret(IReadOnlyDictionary<string, int> context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context[_name];
        }
    }

    private sealed class AddExpression : BinaryExpression<IReadOnlyDictionary<string, int>, int>
    {
        public AddExpression(
            IExpression<IReadOnlyDictionary<string, int>, int> left,
            IExpression<IReadOnlyDictionary<string, int>, int> right) : base(left, right)
        {
        }

        public override int Interpret(IReadOnlyDictionary<string, int> context)
        {
            return checked(Left.Interpret(context) + Right.Interpret(context));
        }
    }

    private sealed class MultiplyExpression : BinaryExpression<IReadOnlyDictionary<string, int>, int>
    {
        public MultiplyExpression(
            IExpression<IReadOnlyDictionary<string, int>, int> left,
            IExpression<IReadOnlyDictionary<string, int>, int> right) : base(left, right)
        {
        }

        public override int Interpret(IReadOnlyDictionary<string, int> context)
        {
            return checked(Left.Interpret(context) * Right.Interpret(context));
        }
    }
}
