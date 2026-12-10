using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;

using Refit;

namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Defines the tax reporting API contract. Every method requires Tax.ViewReadiness.</summary>
public interface ITaxReportingApi
{
    /// <summary>Lists tax years, newest first, with thresholds and the current year marked.</summary>
    [Get("/tax-years")]
    Task<IApiResponse<CollectionResponse<TaxYearResponse>>> ListTaxYearsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a year's threshold, counts and total earnings.</summary>
    [Get("/tax-years/{year}")]
    Task<IApiResponse<TaxYearDetailResponse>> GetTaxYearAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Counts a year's earners, numbers only, for the portal Home.</summary>
    [Get("/tax-years/{year}/earnings/counts")]
    Task<IApiResponse<YearlyEarningsCountsResponse>> GetYearlyEarningsCountsAsync(int year, CancellationToken cancellationToken = default);
}
