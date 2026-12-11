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
            .InclusiveBetween(1, int.MaxValue / 100)
            .WithErrorCode("ListNonRenewalsRequest.PageInvalid")
            .WithMessage("Page must be between 1 and 21474836.");

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("ListNonRenewalsRequest.PageSizeInvalid")
            .WithMessage("Page size must be between 1 and 100.");
    }
}