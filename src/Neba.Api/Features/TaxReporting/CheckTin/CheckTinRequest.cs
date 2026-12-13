using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.CheckTin;

internal sealed class CheckTinRequest
{
    [BindFrom("bowlerId")]
    public string BowlerId { get; set; } = string.Empty;
}
