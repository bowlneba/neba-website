using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternCommandHandler(
    AppDbContext appDbContext,
    IFusionCache cache,
    ILogger<DeleteOilPatternCommandHandler> logger)
    : ICommandHandler<DeleteOilPatternCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(DeleteOilPatternCommand command, CancellationToken cancellationToken)
    {
        var oilPattern = await appDbContext.OilPatterns
            .SingleOrDefaultAsync(p => p.Id == command.OilPatternId, cancellationToken);

        if (oilPattern is null)
        {
            // A retry after a delete that saved but did not clear the cache.
            await cache.RemoveByTagAsync("neba:oil-patterns", token: CancellationToken.None);
            return Result.Deleted;
        }

        var canDelete = oilPattern.EnsureCanDelete(await TournamentNamesAsync(command.OilPatternId, cancellationToken));

        if (canDelete.IsError)
        {
            return canDelete.Errors;
        }

        appDbContext.OilPatterns.Remove(oilPattern);

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (ReferenceConstraintException exception)
        {
            // A tournament took the pattern after the check above.
            logger.LogOilPatternTakenDuringDelete(exception, command.OilPatternId);
            return OilPatternErrors.InUse(await TournamentNamesAsync(command.OilPatternId, cancellationToken));
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogOilPatternChangedDuringDelete(exception, command.OilPatternId);

            if (await appDbContext.OilPatterns.AnyAsync(p => p.Id == command.OilPatternId, cancellationToken))
            {
                return OilPatternErrors.ConcurrentChange;
            }

            return Result.Deleted;
        }

        await cache.RemoveByTagAsync("neba:oil-patterns", token: CancellationToken.None);

        return Result.Deleted;
    }

    private async Task<List<string>> TournamentNamesAsync(OilPatternId id, CancellationToken cancellationToken)
        => await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.OilPatterns.Any(p => p.OilPatternId == id))
            .OrderByDescending(t => t.StartDate)
            .Select(t => t.Name)
            .ToListAsync(cancellationToken);
}

internal static partial class DeleteOilPatternLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern {OilPatternId} was taken by a tournament while being deleted.")]
    public static partial void LogOilPatternTakenDuringDelete(
        this ILogger<DeleteOilPatternCommandHandler> logger, Exception exception, OilPatternId oilPatternId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern {OilPatternId} changed while being deleted.")]
    public static partial void LogOilPatternChangedDuringDelete(
        this ILogger<DeleteOilPatternCommandHandler> logger, Exception exception, OilPatternId oilPatternId);
}