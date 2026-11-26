using System.Text.Json;
using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class ParameterizedCreatorSample
{
    public static void Run()
    {
        var creator = new ExporterCreator();
        var values = new[] { "alpha", "beta", "gamma" };

        // The caller names the format; the creator decides which concrete exporter handles it.
        foreach (var format in new[] { ExportFormat.Csv, ExportFormat.Json })
        {
            var exporter = creator.Create(format);
            Console.WriteLine($"{format}: {exporter.Export(values)}");
        }

        try
        {
            creator.Create((ExportFormat)42);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            Console.WriteLine(
                $"Unsupported format {exception.ActualValue} rejected for parameter '{exception.ParamName}'.");
        }
    }

    private enum ExportFormat
    {
        Csv,
        Json,
    }

    private interface IExporter
    {
        string Export(IReadOnlyList<string> values);
    }

    private sealed class CsvExporter : IExporter
    {
        public string Export(IReadOnlyList<string> values)
        {
            return string.Join(",", values);
        }
    }

    private sealed class JsonExporter : IExporter
    {
        public string Export(IReadOnlyList<string> values)
        {
            return JsonSerializer.Serialize(values);
        }
    }

    private sealed class ExporterCreator : ParameterizedCreator<ExportFormat, IExporter>
    {
        protected override IExporter CreateProduct(ExportFormat format)
        {
            switch (format)
            {
                case ExportFormat.Csv:
                    return new CsvExporter();
                case ExportFormat.Json:
                    return new JsonExporter();
                default:
                    throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported export format.");
            }
        }

        protected override void OnCreate(IExporter product)
        {
            Console.WriteLine($"{GetType().Name} created {product.GetType().Name}.");
        }
    }
}
