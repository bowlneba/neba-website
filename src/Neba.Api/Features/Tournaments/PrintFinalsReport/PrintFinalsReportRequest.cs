using FastEndpoints;

namespace Neba.Api.Features.Tournaments.PrintFinalsReport;

internal sealed class PrintFinalsReportRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }

    [BindFrom("report")]
    public required string Report { get; set; }

    [BindFrom("round")]
    public int? Round { get; set; }

    [BindFrom("includeUndetermined")]
    public bool? IncludeUndetermined { get; set; }
}
