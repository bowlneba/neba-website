using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.TestFactory.Tournaments;

public static class TournamentArtifactInputFactory
{
    public static TournamentArtifactInput Create(
        string? name = null,
        int? category = null,
        int? audience = null,
        string? squadId = null)
        => new()
        {
            Name = name ?? TournamentArtifactFactory.ValidName,
            Category = category ?? ArtifactCategoryValues.Results,
            Audience = audience ?? ArtifactAudienceValues.Public,
            SquadId = squadId
        };
}
