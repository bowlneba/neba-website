using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed record TournamentExistsQuery : IQuery<bool>
{
    public required TournamentId Id { get; init; }
}
