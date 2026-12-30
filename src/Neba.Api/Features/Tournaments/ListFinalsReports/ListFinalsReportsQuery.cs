using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListFinalsReports;

internal sealed record ListFinalsReportsQuery : IQuery<ErrorOr<IReadOnlyCollection<FinalsReportDto>>>
{
    public required TournamentId TournamentId { get; init; }
}
