using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Stats.RegenerateOnSidePrizeCashChanged;

// Side cash is the website's own record, so nothing else asks for the season to be worked out again.
internal sealed class RegenerateOnSidePrizeCashChanged(
    AppDbContext db, SeasonStatsRegenerator regenerator)
    : IDomainEventJob<SidePrizeCashChanged>
{
    public async Task HandleAsync(SidePrizeCashChanged domainEvent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var tournament = await db.Tournaments.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == domainEvent.TournamentId, ct);
        if (tournament is { IsFinished: true })
        {
            await regenerator.RegenerateAsync(tournament.SeasonId, ct);
        }
    }
}
