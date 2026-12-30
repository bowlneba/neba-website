using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.PrintFinalsReport;

internal sealed record PrintFinalsReportQuery : IQuery<ErrorOr<FinalsReportFileDto>>
{
    public required TournamentId TournamentId { get; init; }
    public required FinalsReport Report { get; init; }
    public int? Round { get; init; }
    public bool IncludeUndetermined { get; init; } = true;
}
