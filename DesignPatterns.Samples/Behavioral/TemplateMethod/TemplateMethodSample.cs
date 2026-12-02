using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class TemplateMethodSample
{
    public static void Run()
    {
        var report = new ReportData("Release tasks", ["Implement pattern", "Add tests"]);
        TemplateMethod<ReportData, string> plainText = new PlainTextReport();
        TemplateMethod<ReportData, string> markdown = new MarkdownReport();

        Console.WriteLine("-- Shared workflow, plain-text report --");
        Console.WriteLine(plainText.Execute(report));

        Console.WriteLine("-- Same workflow, Markdown report --");
        Console.WriteLine(markdown.Execute(report));

        Console.WriteLine("-- Optional hooks can remain unchanged --");
        var normalize = new NormalizeKey();
        Console.WriteLine($"Normalized key: {normalize.Execute("  template method  ")}");

        Console.WriteLine("-- Domain validation stops the workflow --");
        try
        {
            plainText.Execute(new ReportData(string.Empty, report.Entries));
        }
        catch (ArgumentException exception) when (exception.ParamName == "input")
        {
            Console.WriteLine($"Report rejected: {exception.ParamName} has no title.");
        }
    }

    private sealed class ReportData
    {
        public ReportData(string title, IReadOnlyList<string> entries)
        {
            Title = title;
            Entries = entries;
        }

        public string Title { get; }

        public IReadOnlyList<string> Entries { get; }
    }

    private abstract class ReportTemplate : TemplateMethod<ReportData, string>
    {
        protected override void OnExecuting(ReportData input)
        {
            if (string.IsNullOrWhiteSpace(input.Title))
            {
                throw new ArgumentException("A report title is required.", nameof(input));
            }

            Console.WriteLine($"Prepare report: {input.Title}");
        }

        protected override void OnExecuted(ReportData input, string result)
        {
            Console.WriteLine($"Completed report: {input.Title}");
        }
    }

    private sealed class PlainTextReport : ReportTemplate
    {
        protected override string ExecuteCore(ReportData input)
        {
            var lines = new[] { input.Title }.Concat(input.Entries.Select(entry => $"- {entry}"));
            return string.Join(Environment.NewLine, lines);
        }
    }

    private sealed class MarkdownReport : ReportTemplate
    {
        protected override string ExecuteCore(ReportData input)
        {
            var lines = new[] { $"# {input.Title}" }.Concat(input.Entries.Select(entry => $"* {entry}"));
            return string.Join(Environment.NewLine, lines);
        }
    }

    private sealed class NormalizeKey : TemplateMethod<string, string>
    {
        protected override string ExecuteCore(string input)
        {
            return input.Trim().ToUpperInvariant();
        }
    }
}
