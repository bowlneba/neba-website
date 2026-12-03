using System.Globalization;

using Microsoft.Data.SqlClient;

using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

// For "the row changed between the job's read and its UPDATE". An update lock lets the job read but blocks its
// UPDATE; change the row, commit, and the UPDATE then matches nothing. Relies on READ_COMMITTED_SNAPSHOT being off,
// the container default.
internal sealed class LegacySoftwareRowHold : IAsyncDisposable
{
    private readonly SqlConnection _connection;
    private readonly SqlTransaction _transaction;
    private readonly int _id;
    private readonly int _sessionId;

    private LegacySoftwareRowHold(SqlConnection connection, SqlTransaction transaction, int id, int sessionId)
    {
        _connection = connection;
        _transaction = transaction;
        _id = id;
        _sessionId = sessionId;
    }

    public static async Task<LegacySoftwareRowHold> AcquireAsync(string connectionString, int id, CancellationToken ct)
    {
        var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT Id FROM Bowlers WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id; SELECT CAST(@@SPID AS int);";
        command.Parameters.AddWithValue("@Id", id);

        await using var reader = await command.ExecuteReaderAsync(ct);
        await reader.NextResultAsync(ct);
        await reader.ReadAsync(ct);

        return new LegacySoftwareRowHold(connection, transaction, id, reader.GetInt32(0));
    }

    // The observer must be an administrator connection, such as LegacySqlServerDatabase.Connection.
    public async Task WaitForBlockedWriterAsync(SqlConnection observer, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));

        while (true)
        {
            await using var command = observer.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id = @Session";
            command.Parameters.AddWithValue("@Session", _sessionId);

            if (Convert.ToInt32(await command.ExecuteScalarAsync(timeout.Token), CultureInfo.InvariantCulture) > 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), timeout.Token);
        }
    }

    public async Task ChangeAndReleaseAsync(LegacySoftwareAddressRow address, CancellationToken ct)
    {
        await LegacySoftwareBowlersTable.SetAddressAsync(_connection, _id, address, transaction: _transaction);
        await _transaction.CommitAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        // Disposing an uncommitted transaction rolls it back.
        await _transaction.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
