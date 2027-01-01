using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.Api.Features.Tournaments.EditSidePrizeFund;

internal sealed class EditSidePrizeFundRequestValidator : Validator<EditSidePrizeFundRequest>
{
    public EditSidePrizeFundRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "EditSidePrizeFundRequest.TournamentId");
        RuleFor(r => r.FundId).IsUlid("Fund ID", "EditSidePrizeFundRequest.FundId");
        RuleFor(r => r.Fund)
            .NotNull().WithMessage("The fund is required.")
            .SetValidator(new SidePrizeFundInputValidator());
    }
}
