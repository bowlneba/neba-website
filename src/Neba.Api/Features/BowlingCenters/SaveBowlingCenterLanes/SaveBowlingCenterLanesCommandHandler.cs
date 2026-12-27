using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;

internal sealed class SaveBowlingCenterLanesCommandHandler(
    AppDbContext appDbContext,
    ILogger<SaveBowlingCenterLanesCommandHandler> logger)
    : ICommandHandler<SaveBowlingCenterLanesCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        SaveBowlingCenterLanesCommand command, CancellationToken cancellationToken)
    {
        var certificationNumber = new CertificationNumber { Value = command.CertificationNumber };

        var center = await appDbContext.BowlingCenters
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .SingleOrDefaultAsync(candidate => candidate.CertificationNumber == certificationNumber, cancellationToken);

        if (center is null)
        {
            return BowlingCenterErrors.NotFound(command.CertificationNumber);
        }

        if (center.Version != command.Version)
        {
            return BowlingCenterErrors.LanesConcurrentChange;
        }

        var ranges = command.Ranges
            .Select(range => LaneRange.Create(range.StartLane, range.EndLane, PinFallType.FromValue(range.PinFallType)))
            .ToList();

        var rangeErrors = ranges.Where(range => range.IsError).SelectMany(range => range.Errors).ToList();

        if (rangeErrors.Count > 0)
        {
            return rangeErrors;
        }

        var reconfigured = center.ReconfigureLanes([.. ranges.Select(range => range.Value)]);

        if (reconfigured.IsError)
        {
            return reconfigured.Errors;
        }

        if (!appDbContext.ChangeTracker.HasChanges())
        {
            return Result.Updated;
        }

        // The version is the center row's xmin, and lane ranges live in another table. Writing the row too
        // moves the version, so a second save from the same read is refused.
        appDbContext.Entry(center).Property(candidate => candidate.Name).IsModified = true;

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        // Two saves at the same moment can also collide on a new range's key, before the version is checked.
        catch (Exception exception) when (exception is DbUpdateConcurrencyException or UniqueConstraintException)
        {
            logger.LogBowlingCenterLanesSaveConflict(exception, command.CertificationNumber);
            return BowlingCenterErrors.LanesConcurrentChange;
        }

        return Result.Updated;
    }
}

internal static partial class SaveBowlingCenterLanesLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowling center {CertificationNumber} changed while its lanes were being saved.")]
    public static partial void LogBowlingCenterLanesSaveConflict(
        this ILogger<SaveBowlingCenterLanesCommandHandler> logger, Exception exception, string certificationNumber);
}