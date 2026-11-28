using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Series.ReplaceFinalist;

namespace Neba.Api.Features.Series.ReplaceFinalist;

internal sealed class ReplaceFinalistRequestValidator : Validator<ReplaceFinalistRequest>
{
    public ReplaceFinalistRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "ReplaceFinalistRequest.Id");

        RuleFor(r => r.Replacement).NotNull()
            .WithErrorCode("ReplaceFinalistRequest.ReplacementRequired").WithMessage("Replacement is required.");

        When(r => r.Replacement is not null, () =>
        {
            RuleFor(r => r.Replacement.Version).GreaterThanOrEqualTo(0)
                .WithErrorCode("ReplaceFinalistRequest.VersionInvalid").WithMessage("Version must be zero or more.");

            RuleFor(r => r.Replacement.OutgoingBowlerId).IsUlid("Outgoing bowler ID", "ReplaceFinalistRequest.OutgoingBowlerId");
            RuleFor(r => r.Replacement.IncomingBowlerId).IsUlid("Incoming bowler ID", "ReplaceFinalistRequest.IncomingBowlerId")
                .NotEqual(r => r.Replacement.OutgoingBowlerId)
                .WithErrorCode("ReplaceFinalistRequest.SameBowler").WithMessage("Choose two different bowlers.");
        });
    }
}
