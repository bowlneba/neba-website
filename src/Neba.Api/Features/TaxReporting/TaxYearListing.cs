namespace Neba.Api.Features.TaxReporting;

/// <summary>A year the picker lists, with its threshold amount when one is seeded.</summary>
internal sealed record TaxYearListing(int Year, decimal? ThresholdAmount);
