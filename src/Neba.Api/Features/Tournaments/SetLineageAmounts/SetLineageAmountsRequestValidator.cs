using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.Lineage;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.SetLineageAmounts;

internal sealed class SetLineageAmountsRequestValidator : Validator<SetLineageAmountsRequest>
{
    public SetLineageAmountsRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "SetLineageAmountsRequest.TournamentId");
        RuleFor(r => r.Amounts).NotNull().WithMessage("The amounts are required.");

        When(r => r.Amounts is not null, () =>
        {
            RuleFor(r => r.Amounts.LineageRate)
                .GreaterThan(0).LessThanOrEqualTo(TournamentLineage.MaximumRate)
                .PrecisionScale(4, 2, ignoreTrailingZeros: true)
                .When(r => r.Amounts.LineageRate is not null);

            RuleFor(r => r.Amounts.TrophyDonation)
                .InclusiveBetween(0, TournamentLineage.MaximumDonation)
                .PrecisionScale(6, 2, ignoreTrailingZeros: true)
                .When(r => r.Amounts.TrophyDonation is not null);

            RuleFor(r => r.Amounts.TypedFinalsGames)
                .InclusiveBetween(0, TournamentLineage.MaximumFinalsGames)
                .When(r => r.Amounts.TypedFinalsGames is not null);
        });
    }
}
