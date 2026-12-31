using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

/// <summary>How many entries a tournament had: the historical figure, else what its squad scores show.</summary>
internal sealed class TournamentEntryCountReader(AppDbContext appDbContext)
{
    /// <summary>Null when neither source says. The tournament must exist.</summary>
    public async Task<int?> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new
            {
                DbId = EF.Property<int>(t, ShadowIdConfiguration.DefaultPropertyName),
                t.TournamentType,
                SquadIds = t.Squads.Select(s => s.Id).ToList()
            })
            .SingleAsync(cancellationToken);

        var historical = await appDbContext.HistoricalTournamentEntries
            .AsNoTracking()
            .Where(e => e.TournamentId == tournament.DbId)
            .Select(e => (int?)e.Entries)
            .SingleOrDefaultAsync(cancellationToken);

        if (historical is not null)
        {
            return historical;
        }

        var pairs = await appDbContext.SquadScores
            .AsNoTracking()
            .Where(s => tournament.SquadIds.Contains(s.SquadId))
            .Select(s => new { s.SquadId, s.BowlerId })
            .Distinct()
            .CountAsync(cancellationToken);

        return pairs > 0 ? pairs / tournament.TournamentType.TeamSize : null;
    }
}
