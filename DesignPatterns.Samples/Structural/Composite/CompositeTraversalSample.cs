using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class CompositeTraversalSample
{
    public static void Run()
    {
        var ceo = new Employee("Avery", "CEO");
        var engineering = new Employee("Morgan", "Engineering");
        var sales = new Employee("Taylor", "Sales");
        ceo.Add(engineering);
        ceo.Add(sales);
        engineering.Add(new Employee("Casey", "Developer"));
        engineering.Add(new Employee("Jordan", "Developer"));
        sales.Add(new Employee("Riley", "Account Executive"));

        Console.WriteLine("-- Organization chart --");
        foreach (var (employee, depth) in ceo.DescendantsWithDepth())
        {
            Console.WriteLine($"{new string(' ', depth * 2)}{employee.Name} - {employee.Title} (depth {depth})");
        }

        Console.WriteLine($"People below {ceo.Name}: {ceo.Descendants().Count()}");
    }

    private sealed class Employee : Composite<IEmployee>, IEmployee
    {
        public Employee(string name, string title)
        {
            Name = name;
            Title = title;
        }

        public string Name { get; }

        public string Title { get; }
    }

    private interface IEmployee
    {
        string Name { get; }

        string Title { get; }
    }
}
