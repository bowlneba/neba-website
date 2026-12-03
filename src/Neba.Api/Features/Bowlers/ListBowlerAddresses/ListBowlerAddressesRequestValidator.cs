using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesRequestValidator
    : Validator<ListBowlerAddressesRequest>
{
    public ListBowlerAddressesRequestValidator()
    {
        RuleFor(r => r.Filter)
            .Must(filter => filter is not null && BowlerAddressFilter.TryFromName(filter, out _))
            .WithErrorCode("ListBowlerAddressesRequest.FilterInvalid")
            .WithMessage("Filter is not known.");

        RuleFor(r => r.Search)
            .MaximumLength(100)
            .WithErrorCode("ListBowlerAddressesRequest.SearchTooLong")
            .WithMessage("Search must be 100 characters or fewer.");

        RuleFor(r => r.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("ListBowlerAddressesRequest.PageInvalid")
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("ListBowlerAddressesRequest.PageSizeInvalid")
            .WithMessage("Page size must be between 1 and 100.");
    }
}
