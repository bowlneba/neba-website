using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

/// <summary>Reads what side prize funds are checked against.</summary>
internal sealed class SidePrizeFundReader(AppDbContext appDbContext)
{
    public async Task<ErrorOr<SidePrizeFundFacts>> ReadFactsAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var header = await appDbContext.Tournaments
            .AsNoTracking()
            // A past tournament's center may have closed since.
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .Where(t => t.Id == id)
            .Select(t => new
            {
                t.TournamentType,
                t.Status,
                t.ResultsRecordedAt,
                t.StartDate,
                t.EndDate,
                Results = t.Results
                    .Select(r => new { r.BowlerId, r.Place, r.Bowler.Gender, r.Bowler.DateOfBirth })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return header is null
            ? TournamentErrors.TournamentNotFound(id)
            : new SidePrizeFundFacts(
                header.TournamentType, header.Status, header.ResultsRecordedAt, header.StartDate, header.EndDate,
                header.Results.ToDictionary(
                    r => r.BowlerId, r => new SidePrizeFundBowler(r.Gender, r.DateOfBirth, r.Place)));
    }
}
