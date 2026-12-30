using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.PrintFinalsReport;

internal sealed class PrintFinalsReportRequestValidator : Validator<PrintFinalsReportRequest>
{
    public PrintFinalsReportRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "PrintFinalsReportRequest.TournamentId");

        RuleFor(r => r.Round)
            .InclusiveBetween(2, 64)
            .WithErrorCode("PrintFinalsReportRequest.RoundOutOfRange")
            .WithMessage("Round must be from 2 to 64.");
    }
}