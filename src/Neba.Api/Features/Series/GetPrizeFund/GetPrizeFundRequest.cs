using FastEndpoints;

namespace Neba.Api.Features.Series.GetPrizeFund;

internal sealed class GetPrizeFundRequest
{
    [BindFrom("id")]
    public required string SeriesId { get; set; }
}
