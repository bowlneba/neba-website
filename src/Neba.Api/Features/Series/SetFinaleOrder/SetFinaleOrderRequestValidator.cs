using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Series.SetFinaleOrder;
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series.SetFinaleOrder;

internal sealed class SetFinaleOrderRequestValidator : Validator<SetFinaleOrderRequest>
{
    public SetFinaleOrderRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "SetFinaleOrderRequest.Id");

        RuleFor(r => r.FinishingOrder).NotNull()
            .WithErrorCode("SetFinaleOrderRequest.FinishingOrderRequired").WithMessage("Finishing order is required.");

        When(r => r.FinishingOrder is not null, () =>
        {
            RuleFor(r => r.FinishingOrder.Version).GreaterThanOrEqualTo(0)
                .WithErrorCode("SetFinaleOrderRequest.VersionInvalid").WithMessage("Version must be zero or more.");

            RuleFor(r => r.FinishingOrder.BowlerIds).Cascade(CascadeMode.Stop)
                .NotNull().WithErrorCode("SetFinaleOrderRequest.BowlerIdsRequired").WithMessage("Bowler IDs are required.")
                .Must(ids => ids.Count <= SeriesPayoutRules.MaxPosition)
                .WithErrorCode("SetFinaleOrderRequest.TooManyBowlers").WithMessage($"At most {SeriesPayoutRules.MaxPosition} bowlers are allowed.")
                .Must(ids => ids.Distinct(StringComparer.Ordinal).Count() == ids.Count)
                .WithErrorCode("SetFinaleOrderRequest.DuplicateBowler").WithMessage("A bowler is listed more than once.");
            RuleForEach(r => r.FinishingOrder.BowlerIds).IsUlid("Bowler ID", "SetFinaleOrderRequest.BowlerId");
        });
    }
}
