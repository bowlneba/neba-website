using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Stats.RegenerateOnFinishedScoresReplaced;

// The management software sends no stats call for this change.
internal sealed class RegenerateOnFinishedScoresReplaced(
    AppDbContext db, SeasonStatsRegenerator regenerator)
    : IDomainEventJob<FinishedScoresReplaced>
{
    public async Task HandleAsync(FinishedScoresReplaced domainEvent, CancellationToken ct)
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