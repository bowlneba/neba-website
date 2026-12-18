namespace Neba.Api.Features.TaxReporting.SetTaxPayAmount;

internal sealed record SavedTaxPayAmountDto(
    decimal Amount, int EntryCountWhenSet, string EnteredByName, DateTimeOffset EnteredAtUtc, uint Version, bool YearReopened)
{
    public override string ToString() => Version.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
