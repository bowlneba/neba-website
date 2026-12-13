using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Identity;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ReturnToSoftware;

internal sealed class ReturnToSoftwareCommandHandler(
    AppDbContext db,
    TinProfiles profiles,
    ICurrentUserService currentUser,
    ISoftwareBowlerRefresh refresh,
    TimeProvider clock)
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

        if (bowler.LegacyId is not { } legacyId)
        {
            return TinProfileErrors.NoSoftwareRecord;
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

        await profiles.TouchBowlerAsync(command.BowlerId, cancellationToken);
        var returned = profile.ReturnToSoftware(
            command.Reason, currentUser.ActorId, command.PerformedByName, clock.GetUtcNow());

        if (returned.IsError)
        {
            return returned.Errors;
        }

        var saved = await profiles.SaveOrConflictAsync(cancellationToken);

        if (saved.IsError)
        {
            return saved.Errors;
        }

        refresh.Queue(legacyId);

        return Result.Updated;
    }
}
