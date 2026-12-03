using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers;

internal static class BowlerAddressSaving
{
    /// <summary>Saves, turning a lost race on the row version into a 409.</summary>
    public static async Task<ErrorOr<Success>> SaveOrConflictAsync(
        AppDbContext appDbContext, BowlerId bowlerId, ILogger logger, CancellationToken cancellationToken)
    {
        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
            return Result.Success;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogBowlerAddressSaveConflict(exception, bowlerId);
            return BowlerErrors.AddressConcurrentChange;
        }
    }
}

internal static partial class BowlerAddressSavingLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowler {BowlerId} changed while its address was being saved.")]
    public static partial void LogBowlerAddressSaveConflict(this ILogger logger, Exception exception, BowlerId bowlerId);
}
