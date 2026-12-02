using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class FacadeLifecycleSample
{
    public static void Run()
    {
        Console.WriteLine("-- Report lifecycle facade --");

        var auditLog = new AuditLog();
        var reports = new ReportFacade(auditLog);
        reports.RunMonthlyReport();
        reports.Dispose();

        Console.WriteLine($"Audit log still open after facade disposal: {!auditLog.IsDisposed}");

        try
        {
            reports.RunMonthlyReport();
        }
        catch (ObjectDisposedException)
        {
            Console.WriteLine("Cannot run a report after the facade is disposed.");
        }

        auditLog.Dispose();
        Console.WriteLine("Audit log closed by its owner.");
    }

    private sealed class ReportFacade : Facade
    {
        public ReportFacade(AuditLog auditLog)
        {
            Register<DatabaseConnection>(() => new DatabaseConnection());
            Register<ReportQuery>(() => new ReportQuery(Get<DatabaseConnection>()));
            Register<MailClient>(() => new MailClient());
            Register(auditLog);
        }

        public void RunMonthlyReport()
        {
            Get<ReportQuery>().Run();
            Get<AuditLog>().Record("Monthly report completed.");
        }
    }

    private sealed class DatabaseConnection : IDisposable
    {
        public DatabaseConnection()
        {
            Console.WriteLine("Database connection opened.");
        }

        public void Dispose()
        {
            Console.WriteLine("Database connection closed.");
        }
    }

    private sealed class ReportQuery : IDisposable
    {
        public ReportQuery(DatabaseConnection connection)
        {
            _ = connection;
            Console.WriteLine("Report query prepared.");
        }

        public void Dispose()
        {
            Console.WriteLine("Report query released.");
        }

        public void Run()
        {
            Console.WriteLine("Report: revenue increased by 8%.");
        }
    }

    private sealed class MailClient : IDisposable
    {
        public MailClient()
        {
            Console.WriteLine("Mail client created.");
        }

        public void Dispose()
        {
            Console.WriteLine("Mail client disposed.");
        }
    }

    private sealed class AuditLog : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }

        public void Record(string message)
        {
            Console.WriteLine($"Audit log: {message}");
        }
    }
}
