using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Files information returns through a vendor. Vendor shapes and text stay behind it. No method resends.
/// </summary>
internal interface IInformationReturnFiler
{
    /// <summary>False when the payer settings are missing.</summary>
    bool IsPayerConfigured { get; }

    /// <summary>True when a sent return reaches the IRS.</summary>
    bool FilesRealReturns { get; }

    RecipientNameFormat FormatRecipient(Name name);

    /// <summary>Creates one vendor submission of drafts.</summary>
    Task<FilerReply<CreatedReturn>> CreateAsync(CreateReturnsRequest request, CancellationToken ct);

    Task<FilerReply<FilerDone>> TransmitAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct);

    /// <summary>
    /// The vendor deletes sent returns too, so check status first. A record it calls gone is Done only when the list
    /// for the form and year no longer shows it; otherwise Unknown.
    /// </summary>
    Task<FilerReply<FilerDone>> DeleteAsync(
        TaxForm form, int taxYear, string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct);

    Task<FilerReply<VendorReturnStatus>> GetStatusAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct);

    /// <summary>Every return the vendor holds for the form and year. Completed only when all pages were read.</summary>
    Task<FilerList> ListAsync(TaxForm form, int taxYear, CancellationToken ct);

    Task<FilerReply<VendorConsent>> GetConsentAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct);

    Task<FilerReply<FilerDone>> OrderMailAsync(IReadOnlyList<VendorReturn> returns, CancellationToken ct);
}
