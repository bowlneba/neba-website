using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.SaveFinalsReport;

internal sealed record SaveFinalsReportCommand
    : ICommand<SavedFinalsReportDto>
{
    public required TournamentId TournamentId { get; init; }
    public required FinalsReport Report { get; init; }
}
