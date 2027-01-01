using FluentValidation;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

/// <summary>Shape checks for a fund; the business rules stay in the aggregate.</summary>
internal sealed class SidePrizeFundInputValidator : AbstractValidator<SidePrizeFundInput>
{
    public SidePrizeFundInputValidator()
    {
        RuleFor(f => f.Name)
            .NotEmpty().WithMessage("Enter a name.")
            .MaximumLength(SidePrizeFund.MaximumNameLength);

        RuleFor(f => f.MinimumAge).InclusiveBetween(1, SidePrizeFund.MaximumAllowedAge);
        RuleFor(f => f.MaximumAge).InclusiveBetween(1, SidePrizeFund.MaximumAllowedAge);

        RuleFor(f => f.Gender)
            .Must(gender => gender is null or "M" or "F")
            .WithMessage("Gender is M, F or empty.");

        RuleFor(f => f.NebaMoney)
            .GreaterThanOrEqualTo(0).LessThanOrEqualTo(SidePrizeFund.MaximumAmount)
            .PrecisionScale(7, 2, ignoreTrailingZeros: true);

        RuleFor(f => f.Contributions).NotNull().WithMessage("The sponsor lines are required.");
        RuleForEach(f => f.Contributions).NotNull().ChildRules(line =>
        {
            line.RuleFor(c => c.SponsorId)
                .Must(id => Ulid.TryParse(id, out _)).WithMessage("Sponsor ID is not a ULID.");
            line.RuleFor(c => c.Amount)
                .GreaterThan(0).LessThanOrEqualTo(SidePrizeFund.MaximumAmount)
                .PrecisionScale(7, 2, ignoreTrailingZeros: true);
        });

        RuleFor(f => f.Places).NotNull().WithMessage("The places are required.");
        RuleForEach(f => f.Places).NotNull().ChildRules(place =>
            place.RuleFor(p => p.Amount)
                .GreaterThan(0).LessThanOrEqualTo(SidePrizeFund.MaximumAmount)
                .PrecisionScale(7, 2, ignoreTrailingZeros: true));
    }
}