using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;

internal sealed class RemoveTaxPayAmountRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    [BindFrom("bowlerId")]
    public string BowlerId { get; set; } = string.Empty;

    [BindFrom("version")]
    public uint? Version { get; set; }
}
