using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxProfile;

internal sealed class GetTaxProfileQueryHandler(AppDbContext db, SsnOnFile ssnOnFile, TimeProvider clock)
    : IQueryHandler<GetTaxProfileQuery, TaxProfileDto?>
{
    public async Task<TaxProfileDto?> HandleAsync(GetTaxProfileQuery query, CancellationToken cancellationToken)
    {
        var bowler = await db.Bowlers.AsNoTracking()
            .Where(candidate => candidate.Id == query.BowlerId)
            .Select(candidate => new { candidate.Name, candidate.LegacyId })
            .SingleOrDefaultAsync(cancellationToken);

        if (bowler is null)
        {
            return null;
        }

        var profile = await db.BowlerTaxProfiles.AsNoTracking()
            .Include(candidate => candidate.History)
            .Include(candidate => candidate.Differences)
            .AsSplitQuery()
            .SingleOrDefaultAsync(candidate => candidate.BowlerId == query.BowlerId, cancellationToken);
        var hasSsn = await ssnOnFile.BowlerIds
            .Where(id => id == query.BowlerId)
            .AnyAsync(cancellationToken);
        var now = clock.GetUtcNow();

        return new TaxProfileDto
        {
            BowlerId = query.BowlerId,
            Name = bowler.Name,
            HasSoftwareRecord = bowler.LegacyId is not null,
            Status = TinStatusLabel.For(profile, hasSsn),
            Owner = (profile?.Owner ?? NameOwner.Software).Name,
            TriesLeft = profile?.TriesLeft(now) ?? BowlerTaxProfile.MaxTries,
            CanTryAgainAtUtc = profile?.CanTryAgainAt(now),
            LastErrorCode = profile?.LastErrorCode,
            Differences = [.. (profile?.Differences ?? [])
                .OrderBy(difference => difference.Field.Value)
                .Select(difference => difference.Field.Name)],
            Verification = VerificationOf(profile),
            History = [.. (profile?.History ?? [])
                .OrderByDescending(entry => entry.PerformedAtUtc)
                .Select(entry => new TaxHistoryDto
                {
                    Action = entry.Action.Name,
                    Reason = entry.Reason,
                    ByName = entry.PerformedByName,
                    AtUtc = entry.PerformedAtUtc,
                })],
            Version = profile?.Version ?? 0,
        };
    }

    private static TaxVerificationDto? VerificationOf(BowlerTaxProfile? profile)
        => profile?.VerifiedAtUtc is { } at
            ? new TaxVerificationDto { AtUtc = at, ByName = profile.VerifiedByName!, Reason = profile.VerificationReason }
            : null;
}
