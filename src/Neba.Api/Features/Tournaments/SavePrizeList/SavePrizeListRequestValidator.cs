using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.SavePrizeList;

internal sealed class SavePrizeListRequestValidator : Validator<SavePrizeListRequest>
{
    private const decimal MaximumAmount = 9999.99m;

    public SavePrizeListRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "SavePrizeListRequest.TournamentId");
        RuleFor(r => r.PrizeList).NotNull().WithMessage("The prize list is required.");

        When(r => r.PrizeList is not null, () =>
        {
            RuleFor(r => r.PrizeList.SidePrizes).NotNull().WithMessage("The side prizes are required.");

            RuleFor(r => r.PrizeList.HighSideCutTotal)
                .GreaterThan(0).LessThanOrEqualTo(MaximumAmount).PrecisionScale(6, 2, ignoreTrailingZeros: true)
                .When(r => r.PrizeList.HighSideCutTotal is not null);

            RuleFor(r => r.PrizeList.PlaceMarks)
                .NotNull().WithMessage("The place marks are required.")
                .Must(marks => marks is null || marks.Select(m => m.BowlerId).Distinct().Count() == marks.Count)
                .WithMessage("Mark each bowler once.");

            RuleForEach(r => r.PrizeList.SidePrizes).ChildRules(prize =>
            {
                prize.RuleFor(p => p.BowlerId).Must(BowlerIdFormat.IsUlid).WithMessage("Bowler ID is not a ULID.");
                prize.RuleFor(p => p.Kind)
                    .Must(value => SidePrizeKind.TryFromValue(value, out _))
                    .WithMessage("Unknown prize kind.");
                prize.RuleFor(p => p.BallReason)
                    .Must(value => value is null || BallPrizeReason.TryFromValue(value.Value, out _))
                    .WithMessage("Unknown ball reason.");
                prize.RuleFor(p => p.Amount)
                    .GreaterThan(0).LessThanOrEqualTo(MaximumAmount).PrecisionScale(6, 2, ignoreTrailingZeros: true)
                    .When(p => p.Amount is not null);
            });

            RuleForEach(r => r.PrizeList.PlaceMarks).ChildRules(mark =>
                mark.RuleFor(m => m.BowlerId).Must(BowlerIdFormat.IsUlid).WithMessage("Bowler ID is not a ULID."));
        });
    }
}
