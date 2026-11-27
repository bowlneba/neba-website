using FastEndpoints;

namespace Neba.Api.Features.Series.GetPrizeFund;

internal sealed class GetPrizeFundRequestValidator : Validator<GetPrizeFundRequest>
{
    public GetPrizeFundRequestValidator()
    {
        RuleFor(r => r.SeriesId).IsUlid("Series ID", "GetPrizeFundRequest.SeriesId");
    }
}
