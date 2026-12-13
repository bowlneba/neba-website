using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetTaxProfile;

internal sealed class GetTaxProfileRequest
{
    [BindFrom("bowlerId")]
    public string BowlerId { get; set; } = string.Empty;
}
