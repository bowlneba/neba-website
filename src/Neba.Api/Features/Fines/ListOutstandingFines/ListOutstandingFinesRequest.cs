using FastEndpoints;

namespace Neba.Api.Features.Fines.ListOutstandingFines;

internal sealed class ListOutstandingFinesRequest
{
    [BindFrom("tournamentId")]
    public string TournamentId { get; set; } = string.Empty;
}
