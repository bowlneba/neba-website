namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// The amounts behind one kind of tax form.
/// </summary>
internal interface ITaxFormAmountSource
{
    /// <summary>Bowlers at or over the year's threshold for this form, not left out.</summary>
    Task<IReadOnlyList<TaxFormAmount>> ListReportableAsync(int year, CancellationToken ct);
}
