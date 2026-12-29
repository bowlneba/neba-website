using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.AddTournamentArtifact;

internal sealed record AddTournamentArtifactCommand
    : ICommand<TournamentArtifactId>
{
    public required TournamentId TournamentId { get; init; }
    public required TournamentArtifactDetails Details { get; init; }
    public required StoredFile File { get; init; }
    public required string AddedBy { get; init; }
}
