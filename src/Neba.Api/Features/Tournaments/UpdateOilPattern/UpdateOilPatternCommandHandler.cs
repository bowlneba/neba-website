using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Kegel;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed class UpdateOilPatternCommandHandler(
    AppDbContext appDbContext,
    IKegelPatternLibrary kegelPatternLibrary,
    IFusionCache cache,
    ILogger<UpdateOilPatternCommandHandler> logger)
    : ICommandHandler<UpdateOilPatternCommand, UpdatedOilPattern>
{
    public async Task<ErrorOr<UpdatedOilPattern>> HandleAsync(
        UpdateOilPatternCommand command, CancellationToken cancellationToken)
    {
        var oilPattern = await appDbContext.OilPatterns
            .SingleOrDefaultAsync(p => p.Id == command.OilPatternId, cancellationToken);

        if (oilPattern is null)
        {
            return OilPatternErrors.NotFound(command.OilPatternId);
        }

        if (oilPattern.Version != command.Version)
        {
            return OilPatternErrors.ConcurrentChange;
        }

        var checkKegel = command.KegelId != oilPattern.KegelId
            || !string.Equals(command.Name, oilPattern.Name, StringComparison.Ordinal);

        var updated = oilPattern.Update(
            command.Name, command.Length, command.Volume, command.LeftRatio, command.RightRatio, command.KegelId);

        if (updated.IsError)
        {
            return updated.Errors;
        }

        IReadOnlyCollection<KegelWarning> warnings = [];

        if (checkKegel && command.KegelId is { } kegelId)
        {
            var check = (await kegelPatternLibrary.CheckAsync(kegelId, command.Name, cancellationToken)).ToWarnings();

            if (check.IsError)
            {
                return check.Errors;
            }

            warnings = check.Value;
        }

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogOilPatternChangedDuringUpdate(exception, command.OilPatternId);
            return OilPatternErrors.ConcurrentChange;
        }
        catch (UniqueConstraintException exception) when (exception.ConstraintProperties.Contains(nameof(OilPattern.KegelId)))
        {
            logger.LogKegelIdTaken(exception, command.KegelId!.Value);
            return OilPatternErrors.KegelIdAlreadyExists(command.KegelId.Value);
        }

        var uses = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.OilPatterns.Any(p => p.OilPatternId == command.OilPatternId))
            .Select(t => new { t.Id, t.SeasonId })
            .ToListAsync(CancellationToken.None);

        await cache.RemoveByTagAsync("neba:oil-patterns", token: CancellationToken.None);

        var tags = uses
            .SelectMany(use => new[] { $"neba:tournaments:{use.Id}", $"neba:tournaments:{use.SeasonId}" })
            .Distinct();

        foreach (var tag in tags)
        {
            await cache.RemoveByTagAsync(tag, token: CancellationToken.None);
        }

        return new UpdatedOilPattern { Warnings = warnings };
    }
}

internal static partial class UpdateOilPatternLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern {OilPatternId} changed while it was being saved.")]
    public static partial void LogOilPatternChangedDuringUpdate(
        this ILogger<UpdateOilPatternCommandHandler> logger, Exception exception, OilPatternId oilPatternId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern not updated: Kegel ID {KegelId} already exists.")]
    public static partial void LogKegelIdTaken(
        this ILogger<UpdateOilPatternCommandHandler> logger, Exception exception, Guid kegelId);
}
