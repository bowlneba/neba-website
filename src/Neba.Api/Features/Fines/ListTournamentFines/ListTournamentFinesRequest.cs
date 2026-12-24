using FastEndpoints;

namespace Neba.Api.Features.Fines.ListTournamentFines;

internal sealed class ListTournamentFinesRequest
{
    [BindFrom("tournamentId")]
    public string TournamentId { get; set; } = string.Empty;
}
