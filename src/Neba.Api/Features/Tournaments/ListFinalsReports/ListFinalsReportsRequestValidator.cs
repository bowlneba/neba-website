using FastEndpoints;

namespace Neba.Api.Features.Tournaments.ListFinalsReports;

internal sealed class ListFinalsReportsRequestValidator : Validator<ListFinalsReportsRequest>
{
    public ListFinalsReportsRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "ListFinalsReportsRequest.TournamentId");
    }
}
