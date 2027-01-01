using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.SaveSidePrizeFundWinners;

internal sealed class SaveSidePrizeFundWinnersRequestValidator : Validator<SaveSidePrizeFundWinnersRequest>
{
    public SaveSidePrizeFundWinnersRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "SaveSidePrizeFundWinnersRequest.TournamentId");
        RuleFor(r => r.FundId).IsUlid("Fund ID", "SaveSidePrizeFundWinnersRequest.FundId");
        RuleFor(r => r.Winners).NotNull().WithMessage("The winners are required.");
        RuleForEach(r => r.Winners).NotNull().ChildRules(winner =>
        {
            winner.RuleFor(w => w.BowlerId).IsUlid("Bowler ID", "SaveSidePrizeFundWinnersRequest.Winners.BowlerId");
            winner.RuleFor(w => w.Amount)
                .GreaterThan(0)
                .LessThanOrEqualTo(SidePrizeFund.MaximumAmount)
                .PrecisionScale(7, 2, true);
        });
    }
}