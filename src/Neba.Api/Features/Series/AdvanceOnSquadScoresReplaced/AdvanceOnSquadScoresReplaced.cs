using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series.AdvanceOnSquadScoresReplaced;

/// <summary>
/// Advances the Series that holds the tournament after a squad's scores were replaced, but only when a Survivor Stage
/// resolved to that squad or the tournament is the Placement Stage's. Any other squad does nothing.
/// </summary>
internal sealed class AdvanceOnSquadScoresReplaced(SeriesAdvancement advancement)
    : IDomainEventJob<SquadScoresReplaced>
{
    public Task HandleAsync(SquadScoresReplaced domainEvent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var tournamentId = domainEvent.TournamentId;
        var squadId = domainEvent.SquadId;

        return advancement.RunForTournamentAsync(
            tournamentId,
            (series, facts, now) => series.Advance(tournamentId, facts, now),
            // A Survivor Stage resolved to the squad, or the Placement Stage, which orders bowlers by their squad scores.
            series => series.Stages.Any(stage =>
                (stage.Kind == StageKind.Survivor && stage.SquadDesignation != null && stage.SquadDesignation.SquadId == squadId)
                || (stage.Kind == StageKind.Placement && stage.TournamentId == tournamentId)),
            ct);
    }
}