using FastEndpoints;

namespace Neba.Api.Features.Tournaments.SaveFinalsReport;

internal sealed class SaveFinalsReportRequestValidator : Validator<SaveFinalsReportRequest>
{
    public SaveFinalsReportRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "SaveFinalsReportRequest.TournamentId");
    }
}