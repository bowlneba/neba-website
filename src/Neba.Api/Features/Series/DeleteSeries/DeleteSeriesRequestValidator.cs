using FastEndpoints;

using FluentValidation;

using Neba.Api.Validation;

namespace Neba.Api.Features.Series.DeleteSeries;

internal sealed class DeleteSeriesRequestValidator : Validator<DeleteSeriesRequest>
{
    public DeleteSeriesRequestValidator()
    {
        RuleFor(r => r.Id)
            .NotEmpty()
            .WithErrorCode("DeleteSeriesRequest.IdRequired")
            .WithMessage("Series ID is required.")
            .MustParseAsUlid()
            .WithErrorCode("DeleteSeriesRequest.IdInvalidLength")
            .WithMessage("Series ID must be a 26-character ULID.");
    }
}