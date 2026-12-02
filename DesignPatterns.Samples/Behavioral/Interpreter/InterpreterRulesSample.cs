using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class InterpreterRulesSample
{
    public static void Run()
    {
        IExpression<AccessContext, bool> rule = new OrExpression(
            new FactExpression("administrator", context => context.IsAdministrator),
            new AndExpression(
                new FactExpression("active", context => context.IsActive),
                new FactExpression("permission", context => context.HasPermission)));

        Console.WriteLine("-- Interpret administrator OR (active AND permission) --");
        PrintDecision("Administrator", rule, new AccessContext(true, false, false));
        PrintDecision("Inactive member", rule, new AccessContext(false, false, true));
        PrintDecision("Active member with permission", rule, new AccessContext(false, true, true));
        PrintDecision("Active member without permission", rule, new AccessContext(false, true, false));
    }

    private static void PrintDecision(string label, IExpression<AccessContext, bool> rule, AccessContext context)
    {
        Console.WriteLine($"{label}:");
        Console.WriteLine($"Allowed: {rule.Interpret(context)}");
    }

    private sealed class AccessContext
    {
        public AccessContext(bool isAdministrator, bool isActive, bool hasPermission)
        {
            IsAdministrator = isAdministrator;
            IsActive = isActive;
            HasPermission = hasPermission;
        }

        public bool IsAdministrator { get; }
        public bool IsActive { get; }
        public bool HasPermission { get; }
    }

    private sealed class FactExpression : IExpression<AccessContext, bool>
    {
        private readonly Func<AccessContext, bool> _evaluate;
        private readonly string _name;

        public FactExpression(string name, Func<AccessContext, bool> evaluate)
        {
            _name = name ?? throw new ArgumentNullException(nameof(name));
            _evaluate = evaluate ?? throw new ArgumentNullException(nameof(evaluate));
        }

        public bool Interpret(AccessContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            var result = _evaluate(context);
            Console.WriteLine($"  {_name} = {result}");
            return result;
        }
    }

    private sealed class AndExpression : BinaryExpression<AccessContext, bool>
    {
        public AndExpression(IExpression<AccessContext, bool> left, IExpression<AccessContext, bool> right)
            : base(left, right)
        {
        }

        public override bool Interpret(AccessContext context)
        {
            return Left.Interpret(context) && Right.Interpret(context);
        }
    }

    private sealed class OrExpression : BinaryExpression<AccessContext, bool>
    {
        public OrExpression(IExpression<AccessContext, bool> left, IExpression<AccessContext, bool> right)
            : base(left, right)
        {
        }

        public override bool Interpret(AccessContext context)
        {
            return Left.Interpret(context) || Right.Interpret(context);
        }
    }
}
