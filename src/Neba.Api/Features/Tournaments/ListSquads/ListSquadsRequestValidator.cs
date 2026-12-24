using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.ListSquads;

internal sealed class ListSquadsRequestValidator : Validator<ListSquadsRequest>
{
    public ListSquadsRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("ListSquadsRequest.TournamentIdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("ListSquadsRequest.TournamentIdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("ListSquadsRequest.TournamentIdInvalidFormat")
            .WithMessage("Tournament ID must be a 26-character ULID.");
    }
}
