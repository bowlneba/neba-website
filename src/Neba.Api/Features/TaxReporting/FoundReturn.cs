namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// A return the vendor holds. <see cref="PayeeReference"/> belongs to the recipient and later creates overwrite it, so
/// it never proves a record is ours.
/// </summary>
internal sealed record FoundReturn(
    string SubmissionId, string RecordId, string? PayeeReference, VendorFilingStatus Filing);
