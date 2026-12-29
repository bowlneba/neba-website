using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.DeleteTournamentArtifact;

internal sealed record DeleteTournamentArtifactCommand
    : ICommand<Deleted>
{
    public required TournamentId TournamentId { get; init; }
    public required TournamentArtifactId ArtifactId { get; init; }
}
