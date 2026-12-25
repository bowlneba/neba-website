using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.GetTournamentSideCuts;

internal sealed class GetTournamentSideCutsRequestValidator
    : Validator<GetTournamentSideCutsRequest>
{
    public GetTournamentSideCutsRequestValidator()
    {
        RuleFor(r => r.Id)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("GetTournamentSideCutsRequest.IdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("GetTournamentSideCutsRequest.IdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("GetTournamentSideCutsRequest.IdInvalidFormat")
            .WithMessage("Tournament ID must be a 26-character ULID.");
    }
}
