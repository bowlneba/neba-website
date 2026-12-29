using Microsoft.EntityFrameworkCore;
using Microsoft.FeatureManagement;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Stats.RegenerateOnFinishedScoresReplaced;

// The management software sends no stats call for this change.
internal sealed class RegenerateOnFinishedScoresReplaced(
    AppDbContext db, IFeatureManager features, SeasonStatsRegenerator regenerator)
    : IDomainEventJob<FinishedScoresReplaced>
{
    public async Task HandleAsync(FinishedScoresReplaced domainEvent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        if (!(await features.ReadStatsSourcesAsync()).HasFlag(StatsSources.Qualifying))
        {
            return;
        }

        var tournament = await db.Tournaments.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == domainEvent.TournamentId, ct);
        if (tournament is { IsFinished: true })
        {
            await regenerator.RegenerateAsync(tournament.SeasonId, ct);
        }
    }
}
