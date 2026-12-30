using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.SaveFinalsReport;

internal sealed class SaveFinalsReportRequestValidator : Validator<SaveFinalsReportRequest>
{
    public SaveFinalsReportRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("SaveFinalsReportRequest.TournamentIdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("SaveFinalsReportRequest.TournamentIdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("SaveFinalsReportRequest.TournamentIdInvalidFormat")
            .WithMessage("Tournament ID must be a 26-character ULID.");
    }
}
