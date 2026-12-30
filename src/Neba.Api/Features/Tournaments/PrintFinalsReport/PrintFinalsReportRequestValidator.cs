using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.PrintFinalsReport;

internal sealed class PrintFinalsReportRequestValidator : Validator<PrintFinalsReportRequest>
{
    public PrintFinalsReportRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("PrintFinalsReportRequest.TournamentIdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("PrintFinalsReportRequest.TournamentIdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("PrintFinalsReportRequest.TournamentIdInvalidFormat")
            .WithMessage("Tournament ID must be a 26-character ULID.");

        RuleFor(r => r.Round)
            .InclusiveBetween(2, 64)
            .WithErrorCode("PrintFinalsReportRequest.RoundOutOfRange")
            .WithMessage("Round must be from 2 to 64.");
    }
}
