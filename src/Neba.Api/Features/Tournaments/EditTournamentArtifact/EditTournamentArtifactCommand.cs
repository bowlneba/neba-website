using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.EditTournamentArtifact;

internal sealed record EditTournamentArtifactCommand
    : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required TournamentArtifactId ArtifactId { get; init; }
    public required TournamentArtifactDetails Details { get; init; }
}
