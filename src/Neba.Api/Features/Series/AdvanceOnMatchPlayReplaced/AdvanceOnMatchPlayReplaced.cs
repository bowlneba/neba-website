using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series.AdvanceOnMatchPlayReplaced;

/// <summary>
/// Advances the Series whose Placement Stage is the tournament after its match play was replaced. Any other tournament
/// does nothing.
/// </summary>
internal sealed class AdvanceOnMatchPlayReplaced(SeriesAdvancement advancement)
    : IDomainEventJob<PlacementMatchPlayReplaced>
{
    public Task HandleAsync(PlacementMatchPlayReplaced domainEvent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var tournamentId = domainEvent.TournamentId;

        return advancement.RunForTournamentAsync(
            tournamentId,
            (series, facts, now) => series.Advance(tournamentId, facts, now),
            series => series.Stages.Any(stage => stage.Kind == StageKind.Placement && stage.TournamentId == tournamentId),
            ct);
    }
}