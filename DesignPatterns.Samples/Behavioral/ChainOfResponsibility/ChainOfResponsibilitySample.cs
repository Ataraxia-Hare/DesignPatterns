using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class ChainOfResponsibilitySample
{
    public static void Run()
    {
        var director = new ExpenseApprover("Director", 10_000m);
        var manager = new ExpenseApprover("Manager", 1_000m, director);
        var teamLead = new ExpenseApprover("Team lead", 100m, manager);

        Console.WriteLine("-- Route expenses to the first eligible approver --");
        Submit(teamLead, new Expense("Office supplies", 75m));
        Submit(teamLead, new Expense("Team lunch", 500m));
        Submit(teamLead, new Expense("Conference", 5_000m));
        Submit(teamLead, new Expense("New equipment", 20_000m));

        Console.WriteLine("-- Enter the same chain at a different handler --");
        Submit(manager, new Expense("Office supplies", 75m));

        Console.WriteLine("-- Reuse the original entry point --");
        Submit(teamLead, new Expense("Office supplies", 75m));
    }

    private static void Submit(Handler<Expense, string> approver, Expense expense)
    {
        if (approver.TryHandle(expense, out var approvedBy))
        {
            Console.WriteLine($"{expense.Description}: approved by {approvedBy}");
        }
        else
        {
            Console.WriteLine($"{expense.Description}: no approver can handle this expense");
        }
    }

    private sealed class Expense
    {
        public Expense(string description, decimal amount)
        {
            if (amount < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Description = description;
            Amount = amount;
        }

        public string Description { get; }
        public decimal Amount { get; }
    }

    private sealed class ExpenseApprover : Handler<Expense, string>
    {
        private readonly string _name;
        private readonly decimal _limit;

        public ExpenseApprover(string name, decimal limit, Handler<Expense, string>? next = null) : base(next)
        {
            _name = name;
            _limit = limit;
        }

        protected override bool TryHandleCore(Expense request, out string result)
        {
            Console.WriteLine($"[{_name}] reviewing {request.Description}");
            if (request.Amount <= _limit)
            {
                result = _name;
                return true;
            }

            result = string.Empty;
            return false;
        }
    }
}
