using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Identity;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.TaxReporting.ChangeLegalName;

internal sealed class ChangeLegalNameCommandHandler(
    AppDbContext db,
    TinProfiles profiles,
    TinSsnReader ssnReader,
    IHasher<BowlerPii> hasher,
    ICurrentUserService currentUser,
    IFusionCache cache,
    ISoftwareBowlerRefresh refresh,
    TimeProvider clock,
    ILogger<ChangeLegalNameCommandHandler> logger)
    : ICommandHandler<ChangeLegalNameCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(ChangeLegalNameCommand command, CancellationToken cancellationToken)
    {
        using var held = await profiles.LockAsync(command.BowlerId, cancellationToken);

        if (held is null)
        {
            return TinProfileErrors.Busy;
        }

        var bowler = await db.Bowlers.SingleOrDefaultAsync(candidate => candidate.Id == command.BowlerId, cancellationToken);

        if (bowler is null)
        {
            return TaxReportingErrors.BowlerNotFound(command.BowlerId);
        }

        var profile = await profiles.FindAsync(command.BowlerId, cancellationToken);

        if (profile is null)
        {
            return TinProfileErrors.NotWebsiteOwned;
        }

        if (profile.Version != command.Version)
        {
            return TinProfileErrors.ConcurrentChange;
        }

        var name = Name.Create(
            command.FirstName.Trim(),
            command.LastName.Trim(),
            string.IsNullOrWhiteSpace(command.MiddleName) ? null : command.MiddleName.Trim(),
            command.Suffix);

        if (name.IsError)
        {
            return name.Errors;
        }

        // Changes the bowler before the later refusals. Nothing is saved on those paths.
        if (!bowler.ChangeLegalName(name.Value))
        {
            return TinProfileErrors.LegalNameUnchanged;
        }

        var hashes = await ssnReader.ReadHashesAsync([bowler.Id], cancellationToken);

        if (!hashes.TryGetValue(bowler.Id, out var ssnHash))
        {
            return TinProfileErrors.NoSsn;
        }

        var changed = profile.ChangeLegalName(
            TinPairHash.Compute(hasher, bowler.Name, ssnHash),
            command.Reason, currentUser.ActorId, command.PerformedByName, clock.GetUtcNow());

        if (changed.IsError)
        {
            return changed.Errors;
        }

        // Name is an owned type: without this the audit event carries no bowler id (as UpdateBowlerSyncJob).
        db.Entry(bowler).State = EntityState.Modified;

        var saved = await profiles.SaveOrConflictAsync(cancellationToken);

        if (saved.IsError)
        {
            return saved.Errors;
        }

        logger.LogLegalNameChanged(command.BowlerId);

        // Saved already, so a dropped request must not leave the old name cached.
        await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: CancellationToken.None);

        // Refreshes the recorded differences now, not at the weekly run.
        if (bowler.LegacyId is { } legacyId)
        {
            refresh.Queue(legacyId);
        }

        return Result.Updated;
    }
}
internal static partial class ChangeLegalNameLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowler {BowlerId}'s legal name was changed.")]
    public static partial void LogLegalNameChanged(
        this ILogger<ChangeLegalNameCommandHandler> logger, BowlerId bowlerId);
}