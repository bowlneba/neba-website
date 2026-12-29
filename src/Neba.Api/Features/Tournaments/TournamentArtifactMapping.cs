using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

internal static class TournamentArtifactMapping
{
    extension(TournamentArtifact artifact)
    {
        public TournamentArtifactDto ToDto()
            => new()
            {
                Id = artifact.Id.Value.ToString(),
                Name = artifact.Name,
                Category = artifact.Category.Name,
                Audience = artifact.Audience.Name,
                ContentType = artifact.File.ContentType,
                SizeInBytes = artifact.File.SizeInBytes,
                SquadId = artifact.SquadId?.Value.ToString(),
                AddedAtUtc = artifact.AddedAtUtc,
                AddedBy = artifact.AddedBy
            };
    }

    extension(TournamentArtifactDto artifact)
    {
        public TournamentArtifactResponse ToResponse(bool includeAddedBy)
            => new()
            {
                Id = artifact.Id,
                Name = artifact.Name,
                Category = artifact.Category,
                Audience = artifact.Audience,
                ContentType = artifact.ContentType,
                SizeInBytes = artifact.SizeInBytes,
                SquadId = artifact.SquadId,
                AddedAtUtc = artifact.AddedAtUtc,
                AddedBy = includeAddedBy ? artifact.AddedBy : null
            };
    }
}
