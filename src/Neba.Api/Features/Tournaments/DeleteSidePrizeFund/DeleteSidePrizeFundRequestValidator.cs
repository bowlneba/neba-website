using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.DeleteSidePrizeFund;

internal sealed class DeleteSidePrizeFundRequestValidator : Validator<DeleteSidePrizeFundRequest>
{
    public DeleteSidePrizeFundRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "DeleteSidePrizeFundRequest.TournamentId");
        RuleFor(r => r.FundId).IsUlid("Fund ID", "DeleteSidePrizeFundRequest.FundId");
    }
}
