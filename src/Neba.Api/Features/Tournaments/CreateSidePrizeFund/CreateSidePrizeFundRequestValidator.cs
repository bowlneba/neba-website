using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.Api.Features.Tournaments.CreateSidePrizeFund;

internal sealed class CreateSidePrizeFundRequestValidator : Validator<CreateSidePrizeFundRequest>
{
    public CreateSidePrizeFundRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "CreateSidePrizeFundRequest.TournamentId");
        RuleFor(r => r.Fund)
            .NotNull().WithMessage("The fund is required.")
            .SetValidator(new SidePrizeFundInputValidator());
    }
}
