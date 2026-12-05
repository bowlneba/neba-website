using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor;

/// <summary>
/// Runs work on one user while holding that user's row lock, so two requests for the same user take turns.
/// </summary>
internal sealed class LockedUserTransaction(SecurityDbContext securityDbContext)
{
    /// <summary>
    /// Locks the user's row, then loads the user and runs <paramref name="work"/>. Every returned result commits,
    /// errors included, so a counted failure is kept. An exception rolls everything back.
    /// </summary>
    /// <param name="userId">The user to lock.</param>
    /// <param name="whenMissing">Returned when no such user exists.</param>
    /// <param name="work">The work. It may run again if the connection drops before the commit starts.</param>
    /// <param name="cancellationToken">Cancels the transaction.</param>
    public Task<ErrorOr<TResult>> ExecuteAsync<TResult>(
        Ulid userId,
        ErrorOr<TResult> whenMissing,
        Func<ApplicationUser, CancellationToken, Task<ErrorOr<TResult>>> work,
        CancellationToken cancellationToken)
    {
        // The connection retries on failure, so a transaction has to run inside the execution strategy.
        var strategy = securityDbContext.Database.CreateExecutionStrategy();

        return strategy.ExecuteAsync(ct => RunAsync(userId, whenMissing, work, ct), cancellationToken);
    }

    private async Task<ErrorOr<TResult>> RunAsync<TResult>(
        Ulid userId,
        ErrorOr<TResult> whenMissing,
        Func<ApplicationUser, CancellationToken, Task<ErrorOr<TResult>>> work,
        CancellationToken cancellationToken)
    {
        securityDbContext.ChangeTracker.Clear();

        await using var transaction = await securityDbContext.Database.BeginTransactionAsync(cancellationToken);

        // An update that changes nothing locks the row until commit. The user is loaded only afterwards, so a
        // request that waited here reads what the one before it wrote.
        var locked = await securityDbContext.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.ConcurrencyStamp, u => u.ConcurrencyStamp), cancellationToken);

        if (locked == 0)
        {
            return whenMissing;
        }

        var user = await securityDbContext.Users.SingleAsync(u => u.Id == userId, cancellationToken);
        var result = await work(user, cancellationToken);

        try
        {
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Wrapped so the execution strategy does not run the work again: the commit may have landed, and a
            // second run would answer as if there were nothing to do, losing recovery codes or an email.
            throw new InvalidOperationException("The outcome of a two-factor change is unknown: its commit failed.", exception);
        }

        return result;
    }
}