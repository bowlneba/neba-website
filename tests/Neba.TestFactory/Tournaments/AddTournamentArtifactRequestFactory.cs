using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.TestFactory.Tournaments;

public static class AddTournamentArtifactRequestFactory
{
    public static AddTournamentArtifactRequest Create(
        string? tournamentId = null,
        TournamentArtifactInput? artifact = null,
        TournamentArtifactFile? file = null)
        => new()
        {
            TournamentId = tournamentId ?? TournamentArtifactIds.ValidTournamentId,
            Artifact = artifact ?? TournamentArtifactInputFactory.Create(),
            File = file ?? new TournamentArtifactFile
            {
                Container = TournamentArtifactFactory.ValidContainer,
                Path = TournamentArtifactFactory.ValidPath,
                ContentType = TournamentArtifactFactory.ValidContentType,
                SizeInBytes = 1024
            }
        };
}
