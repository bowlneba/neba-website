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
                .GreaterThan(0).WithMessage(TournamentLineageErrors.RateOutOfRange.Description)
                .LessThanOrEqualTo(TournamentLineage.MaximumRate).WithMessage(TournamentLineageErrors.RateOutOfRange.Description)
                .PrecisionScale(4, 2, ignoreTrailingZeros: true).WithMessage("The rate can have at most 2 decimals.")
                .When(r => r.Amounts.LineageRate is not null);

            RuleFor(r => r.Amounts.TrophyDonation)
                .InclusiveBetween(0, TournamentLineage.MaximumDonation)
                .WithMessage(TournamentLineageErrors.DonationOutOfRange.Description)
                .PrecisionScale(6, 2, ignoreTrailingZeros: true).WithMessage("The donation can have at most 2 decimals.")
                .When(r => r.Amounts.TrophyDonation is not null);

            RuleFor(r => r.Amounts.TypedFinalsGames)
                .InclusiveBetween(0, TournamentLineage.MaximumFinalsGames)
                .WithMessage(TournamentLineageErrors.FinalsGamesOutOfRange.Description)
                .When(r => r.Amounts.TypedFinalsGames is not null);
        });
    }
}