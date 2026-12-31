using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetLineage;

internal sealed record GetLineageQuery
    : IQuery<ErrorOr<LineageDto>>
{
    public required TournamentId TournamentId { get; init; }
}
