using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Identity;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ReturnToSoftware;

internal sealed class ReturnToSoftwareCommandHandler(
    AppDbContext db,
    TinProfiles profiles,
    ICurrentUserService currentUser,
    ISoftwareBowlerRefresh refresh,
    TimeProvider clock,
    ILogger<ReturnToSoftwareCommandHandler> logger)
    : ICommandHandler<ReturnToSoftwareCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(ReturnToSoftwareCommand command, CancellationToken cancellationToken)
    {
        using var held = await profiles.LockAsync(command.BowlerId, cancellationToken);

        if (held is null)
        {
            return TinProfileErrors.Busy;
        }

        var bowler = await db.Bowlers.AsNoTracking()
            .Where(candidate => candidate.Id == command.BowlerId)
            .Select(candidate => new { candidate.LegacyId })
            .SingleOrDefaultAsync(cancellationToken);

        if (bowler is null)
        {
            return TaxReportingErrors.BowlerNotFound(command.BowlerId);
        }

        var profile = await profiles.FindAsync(command.BowlerId, cancellationToken);

        if (profile is null)
        {
            return TinProfileErrors.NotReturnable;
        }

        if (profile.Version != command.Version)
        {
            return TinProfileErrors.ConcurrentChange;
        }

        if (profile.IsVerified && !command.HasRecentCode)
        {
            return TinProfileErrors.RecentCodeRequired;
        }

        await profiles.TouchBowlerAsync(command.BowlerId, cancellationToken);
        var returned = profile.ReturnToSoftware(
            bowler.LegacyId, command.Reason, currentUser.ActorId, command.PerformedByName, clock.GetUtcNow());

        if (returned.IsError)
        {
            return returned.Errors;
        }

        var saved = await profiles.SaveOrConflictAsync(cancellationToken);

        if (saved.IsError)
        {
            return saved.Errors;
        }

        logger.LogTinReturnedToSoftware(command.BowlerId);

        // The aggregate refuses a bowler with no Software record.
        refresh.Queue(bowler.LegacyId!.Value);

        return Result.Updated;
    }
}
internal static partial class ReturnToSoftwareLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowler {BowlerId} was returned to the Software.")]
    public static partial void LogTinReturnedToSoftware(
        this ILogger<ReturnToSoftwareCommandHandler> logger, BowlerId bowlerId);
}