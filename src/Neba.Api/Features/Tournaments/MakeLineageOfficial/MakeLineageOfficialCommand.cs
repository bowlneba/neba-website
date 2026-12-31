using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.MakeLineageOfficial;

internal sealed record MakeLineageOfficialCommand
    : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required bool IncludeSquads { get; init; }
    public required bool AcceptsProjected { get; init; }
}
