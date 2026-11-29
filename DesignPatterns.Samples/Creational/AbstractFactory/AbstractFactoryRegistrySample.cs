using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class AbstractFactoryRegistrySample
{
    public static void Run()
    {
        // Provider names usually come from configuration, so the lookup ignores their case.
        var registry = new AbstractFactoryRegistry<string, IDatabaseFactory>(StringComparer.OrdinalIgnoreCase);

        // A registered instance already exists, while a creator only runs when its key is requested for the first time.
        registry.Register("sqlserver", new SqlServerFactory());
        registry.Register("sqlite", () => new SqliteFactory());

        var providerNames = registry.Keys.OrderBy(key => key, StringComparer.Ordinal);
        Console.WriteLine($"Registered providers: {string.Join(", ", providerNames)}");

        foreach (var providerName in new[] { "SQLITE", "sqlserver", "sqlite", "oracle" })
        {
            Console.WriteLine($"Using provider '{providerName}':");

            var factory = registry.GetOrDefault(providerName);
            if (factory == null)
            {
                Console.WriteLine("  No provider is registered for this name.");
                continue;
            }

            QueryUsers(factory);
        }

        var isSameFactory = ReferenceEquals(registry.Get("SQLITE"), registry.Get("sqlite"));
        Console.WriteLine($"Same factory for 'SQLITE' and 'sqlite': {isSameFactory}");
    }

    private static void QueryUsers(IDatabaseFactory factory)
    {
        // The connection and the dialect come from the same factory, so the SQL always matches the database.
        var connection = factory.CreateConnection();
        var dialect = factory.CreateDialect();
        connection.Execute(dialect.SelectTop("users", 2));
    }

    private interface IConnection
    {
        void Execute(string sql);
    }

    private interface ISqlDialect
    {
        string SelectTop(string table, int count);
    }

    private interface IDatabaseFactory
    {
        IConnection CreateConnection();

        ISqlDialect CreateDialect();
    }

    private sealed class SqliteConnection : IConnection
    {
        public void Execute(string sql)
        {
            Console.WriteLine($"  [sqlite] {sql}");
        }
    }

    private sealed class SqliteDialect : ISqlDialect
    {
        public string SelectTop(string table, int count)
        {
            return $"SELECT * FROM {table} LIMIT {count}";
        }
    }

    private sealed class SqliteFactory : IDatabaseFactory
    {
        public SqliteFactory()
        {
            Console.WriteLine($"{nameof(SqliteFactory)} created.");
        }

        public IConnection CreateConnection()
        {
            return new SqliteConnection();
        }

        public ISqlDialect CreateDialect()
        {
            return new SqliteDialect();
        }
    }

    private sealed class SqlServerConnection : IConnection
    {
        public void Execute(string sql)
        {
            Console.WriteLine($"  [sqlserver] {sql}");
        }
    }

    private sealed class SqlServerDialect : ISqlDialect
    {
        public string SelectTop(string table, int count)
        {
            return $"SELECT TOP {count} * FROM {table}";
        }
    }

    private sealed class SqlServerFactory : IDatabaseFactory
    {
        public SqlServerFactory()
        {
            Console.WriteLine($"{nameof(SqlServerFactory)} created.");
        }

        public IConnection CreateConnection()
        {
            return new SqlServerConnection();
        }

        public ISqlDialect CreateDialect()
        {
            return new SqlServerDialect();
        }
    }
}
