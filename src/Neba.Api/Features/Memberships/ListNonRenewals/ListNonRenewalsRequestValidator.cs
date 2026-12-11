using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Memberships.ListNonRenewals;

internal sealed class ListNonRenewalsRequestValidator
    : Validator<ListNonRenewalsRequest>
{
    public ListNonRenewalsRequestValidator()
    {
        RuleFor(r => r.Year).IsMembershipYear("ListNonRenewalsRequest");

        RuleFor(r => r.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("ListNonRenewalsRequest.PageInvalid")
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("ListNonRenewalsRequest.PageSizeInvalid")
            .WithMessage("Page size must be between 1 and 100.");
    }
}
