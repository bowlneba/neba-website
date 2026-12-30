using FastEndpoints;

namespace Neba.Api.Features.Tournaments.ListFinalsReports;

internal sealed class ListFinalsReportsRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }
}
