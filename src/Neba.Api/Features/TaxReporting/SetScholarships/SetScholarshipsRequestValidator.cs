using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.TaxReporting.SetScholarships;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.SetScholarships;

internal sealed class SetScholarshipsRequestValidator
    : Validator<SetScholarshipsRequest>
{
    public SetScholarshipsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("SetScholarshipsRequest");

        RuleFor(r => r.BowlerId).IsTinBowlerId("SetScholarshipsRequest");

        RuleFor(r => r.Scholarships)
            .NotNull()
            .WithErrorCode("SetScholarshipsRequest.ScholarshipsRequired")
            .WithMessage("Scholarships are required.");

        When(r => r.Scholarships is not null, () =>
        {
            RuleFor(r => r.Scholarships.Marks)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("SetScholarshipsRequest.MarksRequired")
                .WithMessage("At least one change is required.")
                .Must(marks => marks.All(mark => mark is not null))
                .WithErrorCode("SetScholarshipsRequest.MarkRequired")
                .WithMessage("A change cannot be empty.")
                .Must(marks => marks.Select(mark => mark.TournamentId).Distinct(StringComparer.OrdinalIgnoreCase).Count() == marks.Count)
                .WithErrorCode("SetScholarshipsRequest.TournamentRepeated")
                .WithMessage("A tournament may appear only once.");

            RuleForEach(r => r.Scholarships.Marks)
                .Must(mark => mark is null || BowlerIdFormat.IsUlid(mark.TournamentId))
                .WithErrorCode("SetScholarshipsRequest.TournamentIdInvalid")
                .WithMessage("Tournament ID must be a 26-character ULID.");
        });
    }
}