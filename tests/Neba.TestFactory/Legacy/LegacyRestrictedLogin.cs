using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

using Microsoft.Data.SqlClient;

using Neba.Api.Legacy;
using Neba.TestFactory.Infrastructure;

namespace Neba.TestFactory.Legacy;

// A login with exactly the grants in the script the product owner runs, read from that file so the two cannot
// drift. Logins are server-wide and Respawn leaves them, so each gets a unique name and is dropped on dispose.
internal sealed partial class LegacyRestrictedLogin : IAsyncDisposable
{
    private const string ScriptPath = "data-migration/v1.5.0- Software Write Grants.sql";

    private readonly LegacySqlServerDatabase _database;
    private readonly string _name;

    private LegacyRestrictedLogin(LegacySqlServerDatabase database, string name, string password)
    {
        _database = database;
        _name = name;
        Settings = new LegacySettings
        {
            ConnectionString = database.ConnectionString,
            WriteUsername = name,
            WritePassword = password
        };
    }

    // Give these to LegacyWriteConnectionFactory through Options.Create.
    public LegacySettings Settings { get; }

    // The Bowlers table must exist first.
    public static async Task<LegacyRestrictedLogin> CreateAsync(LegacySqlServerDatabase database, CancellationToken ct)
    {
        var name = $"web_write_{Guid.NewGuid():N}";
        // The semicolon and equals sign prove the connection string builder quotes the password.
        var password = $"Aa1!;={Guid.NewGuid():N}";
        var login = new LegacyRestrictedLogin(database, name, password);

        await login.ExecuteAsync(
            $"CREATE LOGIN [{name}] WITH PASSWORD = N'{password}', CHECK_POLICY = OFF; CREATE USER [{name}] FOR LOGIN [{name}];",
            ct);

        try
        {
            await login.ExecuteAsync(await ReadGrantsAsync(name, ct), ct);
        }
        catch
        {
            await login.DisposeAsync();
            throw;
        }

        return login;
    }

    public async Task<SqlConnection> OpenAsync(CancellationToken ct)
    {
        var connection = new SqlConnection(LegacyWriteConnectionFactory.BuildConnectionString(Settings));
        await connection.OpenAsync(ct);
        return connection;
    }

    public async ValueTask DisposeAsync()
    {
        // A pooled session would keep the login from being dropped.
        await using (var connection = new SqlConnection(LegacyWriteConnectionFactory.BuildConnectionString(Settings)))
        {
            SqlConnection.ClearPool(connection);
        }

        await ExecuteAsync($"DROP USER [{_name}]; DROP LOGIN [{_name}];", CancellationToken.None);
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Generated names and a script from the repository.")]
    private async Task ExecuteAsync(string sql, CancellationToken ct)
    {
        await using var command = _database.Connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct);
    }

    // Only the batch holding the grants: the script's user creation and checks are for a person to run.
    private static async Task<string> ReadGrantsAsync(string name, CancellationToken ct)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, ScriptPath)))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new FileNotFoundException("The grant script was not found above the test output folder.", ScriptPath);
        }

        var script = await File.ReadAllTextAsync(Path.Combine(directory.FullName, ScriptPath), ct);
        var grants = BatchSeparator().Split(script)
            .Single(batch => batch.Contains("GRANT SELECT", StringComparison.Ordinal));

        return grants.Replace("<write-user>", name, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex BatchSeparator();
}
