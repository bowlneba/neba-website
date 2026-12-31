using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.PrintLineage;

internal sealed record PrintLineageQuery
    : IQuery<ErrorOr<LineageFileDto>>
{
    public required TournamentId TournamentId { get; init; }
    public required bool IncludeSquads { get; init; }
}
