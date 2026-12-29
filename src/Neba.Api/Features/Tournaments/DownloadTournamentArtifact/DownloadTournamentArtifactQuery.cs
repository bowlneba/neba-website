using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

internal sealed record DownloadTournamentArtifactQuery
    : IQuery<ErrorOr<TournamentArtifactFileDto>>
{
    public required TournamentId TournamentId { get; init; }
    public required TournamentArtifactId ArtifactId { get; init; }
    public required bool IncludeStaffOnly { get; init; }
}
