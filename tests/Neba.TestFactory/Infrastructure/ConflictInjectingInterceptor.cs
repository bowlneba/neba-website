using Microsoft.EntityFrameworkCore.Diagnostics;

using Neba.Api.Features.Bowlers.Domain;

using Npgsql;

namespace Neba.TestFactory.Infrastructure;

// Changes a row from another connection just before the first N saves, so those saves lose the race on xmin.
// Attach only to the context under test: fixture.CreateDbContext(interceptor).
// The weekly job saves a chunk and then each row, so times: 2 hits the chunk and the first row attempt.
public sealed class ConflictInjectingInterceptor(Func<CancellationToken, Task> interfere, int times = 1)
    : SaveChangesInterceptor
{
    private int _remaining = times;

    public int Injected { get; private set; }

    public static ConflictInjectingInterceptor ForBowler(string connectionString, BowlerId bowlerId, int times = 1)
        => new(cancellationToken => TouchBowlerAsync(connectionString, bowlerId, cancellationToken), times);

    // Setting a column to itself still makes a new row version.
    public static async Task TouchBowlerAsync(string connectionString, BowlerId bowlerId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "UPDATE app.bowlers SET last_name = last_name WHERE domain_id = @id", connection);
        command.Parameters.AddWithValue("id", bowlerId.Value.ToString());

        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The bowler to change was not found.");
        }
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (_remaining > 0)
        {
            _remaining--;
            await interfere(cancellationToken);
            Injected++;
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
