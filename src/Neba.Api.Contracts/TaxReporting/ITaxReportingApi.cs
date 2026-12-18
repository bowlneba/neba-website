using Neba.Api.Contracts.TaxReporting.ChangeLegalName;
using Neba.Api.Contracts.TaxReporting.CheckAllUnverifiedTins;
using Neba.Api.Contracts.TaxReporting.CheckTin;
using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Contracts.TaxReporting.GetTaxProfile;
using Neba.Api.Contracts.TaxReporting.GetTaxProfileCounts;
using Neba.Api.Contracts.TaxReporting.GetTaxReturnCounts;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListTinDifferences;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;
using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Contracts.TaxReporting.ReturnToSoftware;
using Neba.Api.Contracts.TaxReporting.SetScholarships;
using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.Api.Contracts.TaxReporting.VerifyTinManually;

using Refit;

namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Defines the tax reporting API contract. Reading requires Tax.ViewReadiness.</summary>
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
        string? tinStatus = null,
        CancellationToken cancellationToken = default);

    /// <summary>Counts a year's earners, numbers only, for the portal Home.</summary>
    [Get("/tax-years/{year}/earnings/counts")]
    Task<IApiResponse<YearlyEarningsCountsResponse>> GetYearlyEarningsCountsAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Gets one bowler's earnings sources for a year.</summary>
    [Get("/tax-years/{year}/earnings/{bowlerId}")]
    Task<IApiResponse<BowlerYearlyEarningsResponse>> GetBowlerYearlyEarningsAsync(
        int year, string bowlerId, CancellationToken cancellationToken = default);

    /// <summary>Marks or clears a bowler's prizes as scholarship money. Requires Tax.File.</summary>
    [Put("/tax-years/{year}/earnings/{bowlerId}/scholarships")]
    Task<IApiResponse> SetScholarshipsAsync(
        int year, string bowlerId, SetScholarshipsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a year is ready to file.</summary>
    [Get("/tax-years/{year}/readiness")]
    Task<IApiResponse<TaxYearReadinessResponse>> GetTaxYearReadinessAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Lists bowlers whose Software record differs from what the website holds.</summary>
    [Get("/tax-profiles/differences")]
    Task<IApiResponse<CollectionResponse<TinDifferenceResponse>>> ListTinDifferencesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets one bowler's tax record.</summary>
    [Get("/tax-profiles/{bowlerId}")]
    Task<IApiResponse<TaxProfileResponse>> GetTaxProfileAsync(string bowlerId, CancellationToken cancellationToken = default);

    /// <summary>Counts for the portal Home.</summary>
    [Get("/tax-profiles/counts")]
    Task<IApiResponse<TaxProfileCountsResponse>> GetTaxProfileCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>Sends one bowler's name and SSN to be checked. Requires Tax.VerifyTin.</summary>
    [Post("/tax-profiles/{bowlerId}/tin-checks")]
    Task<IApiResponse<TinCheckResponse>> CheckTinAsync(string bowlerId, CancellationToken cancellationToken = default);

    /// <summary>Queues a check for every unverified reportable bowler of a year. Requires Tax.VerifyTin.</summary>
    [Post("/tax-years/{year}/tin-checks")]
    Task<IApiResponse<CheckAllUnverifiedTinsResponse>> CheckAllUnverifiedTinsAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Verifies a failed pair by hand. Requires Tax.VerifyTin and a recent two-factor code.</summary>
    [Put("/tax-profiles/{bowlerId}/manual-verification")]
    Task<IApiResponse> VerifyTinManuallyAsync(string bowlerId, VerifyTinManuallyRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes a website-owned legal name. Requires Tax.VerifyTin and a recent two-factor code.</summary>
    [Put("/tax-profiles/{bowlerId}/legal-name")]
    Task<IApiResponse> ChangeLegalNameAsync(string bowlerId, ChangeLegalNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gives a bowler back to the Software. Requires Tax.VerifyTin and a recent two-factor code.</summary>
    [Put("/tax-profiles/{bowlerId}/name-owner")]
    Task<IApiResponse> ReturnToSoftwareAsync(string bowlerId, ReturnToSoftwareRequest request, CancellationToken cancellationToken = default);

    /// <summary>Everything the filing page shows.</summary>
    [Get("/tax-years/{year}/forms/{form}/returns")]
    Task<IApiResponse<FilingReviewResponse>> GetFilingReviewAsync(int year, string form, CancellationToken cancellationToken = default);

    /// <summary>Returns that need attention, numbers only.</summary>
    [Get("/tax-years/{year}/forms/{form}/returns/counts")]
    Task<IApiResponse<TaxReturnCountsResponse>> GetTaxReturnCountsAsync(int year, string form, CancellationToken cancellationToken = default);

    /// <summary>Discards every unsent draft. Requires Tax.File and a recent two-factor code.</summary>
    [Delete("/tax-years/{year}/forms/{form}/drafts")]
    Task<IApiResponse> DiscardTaxReturnDraftsAsync(int year, string form, CancellationToken cancellationToken = default);

    /// <summary>Discards one unsent draft. Requires Tax.File and a recent two-factor code.</summary>
    [Delete("/tax-returns/{id}")]
    Task<IApiResponse> DiscardTaxReturnAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Prepares drafts. Requires Tax.File and a recent two-factor code.</summary>
    [Post("/tax-years/{year}/forms/{form}/returns")]
    Task<IApiResponse<PrepareTaxReturnsResponse>> PrepareTaxReturnsAsync(
        int year, string form, PrepareTaxReturnsRequest request, CancellationToken cancellationToken = default);

    /// <summary>A filing action and its results.</summary>
    [Get("/tax-filings/{id}")]
    Task<IApiResponse<TaxFilingResponse>> GetTaxFilingAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Sends the drafts. Requires Tax.File and a recent two-factor code.</summary>
    [Post("/tax-years/{year}/forms/{form}/transmissions")]
    Task<IApiResponse<FileTaxReturnsResponse>> FileTaxReturnsAsync(
        int year, string form, FileTaxReturnsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Orders a mailed copy. Requires Tax.File and a recent two-factor code.</summary>
    [Post("/tax-returns/{id}/mailed-copy")]
    Task<IApiResponse> OrderMailedCopyAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Records that a return was corrected in TaxBandits. Requires Tax.File and a recent two-factor code.</summary>
    [Put("/tax-returns/{id}/correction")]
    Task<IApiResponse> MarkTaxReturnCorrectedAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Gets a year's pay amounts and whether pay is complete.</summary>
    [Get("/tax-years/{year}/pay")]
    Task<IApiResponse<TaxPayResponse>> GetTaxPayAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Gets a year's entry count, tournament by tournament.</summary>
    [Get("/tax-years/{year}/pay/entry-count")]
    Task<IApiResponse<TaxPayEntryCountResponse>> GetTaxPayEntryCountAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes a bowler's pay for the year. Requires Tax.EnterPay.</summary>
    [Put("/tax-years/{year}/pay/amounts/{bowlerId}")]
    Task<IApiResponse<SetTaxPayAmountResponse>> SetTaxPayAmountAsync(
        int year, string bowlerId, SetTaxPayAmountRequest request, CancellationToken cancellationToken = default);

    /// <summary>Removes a bowler's pay for the year. Requires Tax.EnterPay.</summary>
    [Delete("/tax-years/{year}/pay/amounts/{bowlerId}")]
    Task<IApiResponse> RemoveTaxPayAmountAsync(int year, string bowlerId, uint version, CancellationToken cancellationToken = default);

    /// <summary>Marks the year's pay complete. Requires Tax.EnterPay.</summary>
    [Put("/tax-years/{year}/pay/completion")]
    Task<IApiResponse<MarkTaxPayCompleteResponse>> MarkTaxPayCompleteAsync(
        int year, MarkTaxPayCompleteRequest request, CancellationToken cancellationToken = default);
}