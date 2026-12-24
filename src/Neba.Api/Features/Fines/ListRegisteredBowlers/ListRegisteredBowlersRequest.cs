using FastEndpoints;

namespace Neba.Api.Features.Fines.ListRegisteredBowlers;

internal sealed class ListRegisteredBowlersRequest
{
    [BindFrom("tournamentId")]
    public string TournamentId { get; set; } = string.Empty;
}
