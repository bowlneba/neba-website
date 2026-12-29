using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

internal static class TournamentArtifactInputMapper
{
    extension(TournamentArtifactInput input)
    {
        public TournamentArtifactDetails ToDetails()
            => new()
            {
                Name = input.Name,
                Category = ArtifactCategory.FromValue(input.Category),
                Audience = ArtifactAudience.FromValue(input.Audience),
                SquadId = input.SquadId is { } squadId ? new SquadId(squadId) : null
            };
    }
}
