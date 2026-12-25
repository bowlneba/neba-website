using FastEndpoints;

using FluentValidation;

using Neba.Api.Features.Fines.Domain;

namespace Neba.Api.Features.Fines.ListFines;

internal sealed class ListFinesRequestValidator
    : Validator<ListFinesRequest>
{
    public ListFinesRequestValidator()
    {
        RuleFor(r => r.Year)
            .InclusiveBetween(2000, 2100)
            .WithErrorCode("ListFinesRequest.YearInvalid")
            .WithMessage("Year must be from 2000 to 2100.");

        RuleFor(r => r.Status)
            .Must(status => status is null || FineStatus.TryFromName(status, out _))
            .WithErrorCode("ListFinesRequest.StatusInvalid")
            .WithMessage("Status must be Unpaid, Paid or Waived.");

        RuleFor(r => r.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("ListFinesRequest.PageInvalid")
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("ListFinesRequest.PageSizeInvalid")
            .WithMessage("Page size must be between 1 and 100.");
    }
}