namespace Neba.Api.Features.TaxReporting.MarkTaxPayComplete;

internal sealed record CompletedTaxPayDto(string CompletedByName, DateTimeOffset CompletedAtUtc)
{
    // Never the name.
    public override string ToString() => CompletedAtUtc.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
}
