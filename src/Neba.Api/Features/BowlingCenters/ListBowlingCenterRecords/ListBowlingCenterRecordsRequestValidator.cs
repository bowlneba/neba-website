using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsRequestValidator
    : Validator<ListBowlingCenterRecordsRequest>
{
    public ListBowlingCenterRecordsRequestValidator()
    {
        RuleFor(r => r.Search)
            .MaximumLength(100)
            .WithErrorCode("ListBowlingCenterRecordsRequest.SearchTooLong")
            .WithMessage("Search must be 100 characters or fewer.");

        RuleFor(r => r.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("ListBowlingCenterRecordsRequest.PageInvalid")
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("ListBowlingCenterRecordsRequest.PageSizeInvalid")
            .WithMessage("Page size must be between 1 and 100.");
    }
}
