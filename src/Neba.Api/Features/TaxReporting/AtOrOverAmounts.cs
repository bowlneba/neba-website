namespace Neba.Api.Features.TaxReporting;

/// <summary>Everyone at or over a year's threshold, split by whether they are left out.</summary>
internal sealed record AtOrOverAmounts(IReadOnlyList<TaxFormAmount> Reportable, IReadOnlyList<TaxFormAmount> LeftOut);