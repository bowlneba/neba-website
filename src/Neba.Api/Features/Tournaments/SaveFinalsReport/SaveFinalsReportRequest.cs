using FastEndpoints;

namespace Neba.Api.Features.Tournaments.SaveFinalsReport;

internal sealed class SaveFinalsReportRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }

    [BindFrom("report")]
    public required string Report { get; set; }
}
