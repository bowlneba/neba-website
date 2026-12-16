using System.Diagnostics.CodeAnalysis;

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

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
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

        // No profile reads as version 0.
        if ((profile?.Version ?? 0) != command.Version)
        {
            return TinProfileErrors.ConcurrentChange;
        }

        var name = Name.Create(
            command.FirstName.Trim(),
            command.LastName.Trim(),
            TrimToNull(command.MiddleName),
            command.Suffix,
            TrimToNull(command.Nickname));

        if (name.IsError)
        {
            return name.Errors;
        }

        // Compared trimmed, so stray spaces in a synced name never turn a nickname edit into a legal one.
        var current = bowler.Name;
        var legalNameChanged = name.Value with { Nickname = null } != current with
        {
            FirstName = current.FirstName.Trim(),
            LastName = current.LastName.Trim(),
            MiddleName = TrimToNull(current.MiddleName),
            Nickname = null,
        };

        if (legalNameChanged && profile?.IsVerified == true && !command.HasRecentCode)
        {
            return TinProfileErrors.RecentCodeRequired;
        }

        // Changes the bowler before the later refusals. Nothing is saved on those paths.
        if (!bowler.ChangeName(legalNameChanged ? name.Value : current with { Nickname = name.Value.Nickname }))
        {
            return TinProfileErrors.NameUnchanged;
        }

        var hashes = await ssnReader.ReadHashesAsync([bowler.Id], cancellationToken);

        if (!hashes.TryGetValue(bowler.Id, out var ssnHash))
        {
            return TinProfileErrors.NoSsn;
        }

        if (profile is null)
        {
            profile = BowlerTaxProfile.Create(bowler.Id);
            db.Add(profile);
        }

        var changed = profile.ChangeName(
            TinPairHash.Compute(hasher, bowler.Name, ssnHash), legalNameChanged,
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

        logger.LogNameChanged(command.BowlerId);

        // Saved already, so a dropped request must not leave the old name cached.
        await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: CancellationToken.None);

        // Refreshes the recorded differences now, not at the weekly run.
        if (bowler.LegacyId is { } legacyId)
        {
            refresh.Queue(legacyId);
        }

        return Result.Updated;
    }

    private static string? TrimToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
internal static partial class ChangeLegalNameLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowler {BowlerId}'s name was changed.")]
    public static partial void LogNameChanged(
        this ILogger<ChangeLegalNameCommandHandler> logger, BowlerId bowlerId);
}