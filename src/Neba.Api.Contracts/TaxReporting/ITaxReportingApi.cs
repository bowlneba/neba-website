using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;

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

    /// <summary>Lists one page of a year's earners, highest total first.</summary>
    [Get("/tax-years/{year}/earnings")]
    Task<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>> ListYearlyEarningsAsync(
        int year,
        string? filter = null,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);

    /// <summary>Counts a year's earners, numbers only, for the portal Home.</summary>
    [Get("/tax-years/{year}/earnings/counts")]
    Task<IApiResponse<YearlyEarningsCountsResponse>> GetYearlyEarningsCountsAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Gets one bowler's earnings sources for a year.</summary>
    [Get("/tax-years/{year}/earnings/{bowlerId}")]
    Task<IApiResponse<BowlerYearlyEarningsResponse>> GetBowlerYearlyEarningsAsync(
        int year, string bowlerId, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a year is ready to file.</summary>
    [Get("/tax-years/{year}/readiness")]
    Task<IApiResponse<TaxYearReadinessResponse>> GetTaxYearReadinessAsync(int year, CancellationToken cancellationToken = default);
}
