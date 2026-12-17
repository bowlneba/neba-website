using System.Diagnostics.CodeAnalysis;

using Npgsql;

using Testcontainers.PostgreSql;

namespace Neba.TestFactory.Infrastructure;

/// <summary>
/// A database on one Postgres container shared by the whole test process. Starting a container for every test
/// class (over a hundred of them) made a slow Docker start fail whole classes at random, so the container
/// starts once and each fixture creates, and later drops, its own database. Fixtures stay isolated from each
/// other and can run in parallel.
/// </summary>
/// <remarks>
/// A fixture given a <see cref="PostgreSqlTemplate"/> copies an already migrated database. Migrating each class's
/// database from empty cost more than the tests did.
/// </remarks>
[SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities",
    Justification = "The database name is a GUID this class generates, not user input. DDL cannot parameterize identifiers.")]
internal sealed class PostgreSqlFixture(PostgreSqlTemplate? template = null) : IAsyncLifetime
{
    private const int StartAttempts = 3;

    private static readonly SemaphoreSlim StartLock = new(1, 1);
    private static PostgreSqlContainer? _sharedContainer;
    private static readonly SemaphoreSlim TemplateLock = new(1, 1);
    private static readonly HashSet<string> Templates = [];

    private readonly string _databaseName = $"test_{Guid.NewGuid():N}";
    private string? _adminConnectionString;

    public string ConnectionString { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var container = await GetSharedContainerAsync();
        _adminConnectionString = WithTimeouts(container.GetConnectionString());

        if (template is not null)
        {
            await EnsureTemplateAsync(_adminConnectionString, template);
        }

        var source = template is null ? string.Empty : $" TEMPLATE \"{template.Name}\"";
        await ExecuteAsync(_adminConnectionString, $"CREATE DATABASE \"{_databaseName}\"{source}");

        ConnectionString = DatabaseConnectionString(_adminConnectionString, _databaseName);
    }

    public async ValueTask DisposeAsync()
    {
        if (_adminConnectionString is null)
        {
            return;
        }

        // Pooled connections to the database would block dropping it.
        await using (var pooled = new NpgsqlConnection(ConnectionString))
        {
            NpgsqlConnection.ClearPool(pooled);
        }

        await using var admin = new NpgsqlConnection(_adminConnectionString);
        await admin.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)", admin);
        await drop.ExecuteNonQueryAsync();
    }

    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope",
        Justification = "The caller owns the connection and disposes it.")]
    public async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    private static async Task EnsureTemplateAsync(string adminConnectionString, PostgreSqlTemplate template)
    {
        await TemplateLock.WaitAsync();

        try
        {
            if (!Templates.Contains(template.Name))
            {
                await CreateTemplateAsync(adminConnectionString, template);
                Templates.Add(template.Name);
            }
        }
        finally
        {
            TemplateLock.Release();
        }
    }

    private static async Task CreateTemplateAsync(string adminConnectionString, PostgreSqlTemplate template)
    {
        await ExecuteAsync(adminConnectionString, $"CREATE DATABASE \"{template.Name}\"");

        var connectionString = DatabaseConnectionString(adminConnectionString, template.Name);
        await template.MigrateAsync(connectionString);

        // Postgres refuses to copy a database that has open connections, pooled ones included.
        await using var pooled = new NpgsqlConnection(connectionString);
        NpgsqlConnection.ClearPool(pooled);
    }

    private static string DatabaseConnectionString(string adminConnectionString, string databaseName)
        => new NpgsqlConnectionStringBuilder(adminConnectionString) { Database = databaseName }.ConnectionString;

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<PostgreSqlContainer> GetSharedContainerAsync()
    {
        await StartLock.WaitAsync();

        try
        {
            if (_sharedContainer is not null)
            {
                return _sharedContainer;
            }

            var attempt = 0;

            while (true)
            {
                attempt++;
                var container = new PostgreSqlBuilder("postgres:17")
                    // Test classes run in parallel, each with its own database and connection pool.
                    .WithCommand("-c", "max_connections=500")
                    .Build();

                try
                {
                    await container.StartAsync();
                    _sharedContainer = container;

                    return container;
                }
                catch (Exception) when (attempt < StartAttempts)
                {
                    await container.DisposeAsync();
                }
            }
        }
        finally
        {
            StartLock.Release();
        }
    }

    // A loaded Docker host can take longer than Npgsql's 15 second default to accept a connection.
    private static string WithTimeouts(string connectionString)
        => new NpgsqlConnectionStringBuilder(connectionString) { Timeout = 60, CommandTimeout = 60 }.ConnectionString;
}

/// <summary>A migrated database, built once per test process, that fixtures copy.</summary>
internal sealed record PostgreSqlTemplate(string Name, Func<string, Task> MigrateAsync);