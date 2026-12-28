using FastEndpoints;

using FluentValidation;

using Neba.Api.Validation;

namespace Neba.Api.Features.Series.GetSeries;

internal sealed class GetSeriesRequestValidator : Validator<GetSeriesRequest>
{
    public GetSeriesRequestValidator()
    {
        RuleFor(r => r.SeriesId)
            .NotEmpty()
            .WithErrorCode("GetSeriesRequest.SeriesIdRequired")
            .WithMessage("Series ID is required.")
            .MustParseAsUlid()
            .WithErrorCode("GetSeriesRequest.SeriesIdInvalidLength")
            .WithMessage("Series ID must be a 26-character ULID.");
    }
}