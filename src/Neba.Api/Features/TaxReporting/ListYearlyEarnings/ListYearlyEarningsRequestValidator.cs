using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.ListYearlyEarnings;

internal sealed class ListYearlyEarningsRequestValidator
    : Validator<ListYearlyEarningsRequest>
{
    public ListYearlyEarningsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("ListYearlyEarningsRequest");

        RuleFor(r => r.Filter)
            .Must(filter => filter is not null && YearlyEarningsFilter.TryFromName(filter, out _))
            .WithErrorCode("ListYearlyEarningsRequest.FilterInvalid")
            .WithMessage("Filter is not known.");

        RuleFor(r => r.TinStatus)
            .Must(status => status is null || TinStatusValues.All.Contains(status))
            .WithErrorCode("ListYearlyEarningsRequest.TinStatusInvalid")
            .WithMessage("TIN status is not known.");

        RuleFor(r => r.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("ListYearlyEarningsRequest.PageInvalid")
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("ListYearlyEarningsRequest.PageSizeInvalid")
            .WithMessage("Page size must be between 1 and 100.");
    }
}