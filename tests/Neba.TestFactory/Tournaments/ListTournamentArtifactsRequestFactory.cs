using Neba.Api.Features.Tournaments.ListTournamentArtifacts;

namespace Neba.TestFactory.Tournaments;

internal static class ListTournamentArtifactsRequestFactory
{
    public static ListTournamentArtifactsRequest Create(
        string? tournamentId = null)
        => new()
        {
            TournamentId = tournamentId ?? TournamentArtifactIds.ValidTournamentId
        };
}
