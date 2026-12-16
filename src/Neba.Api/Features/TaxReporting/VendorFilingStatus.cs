namespace Neba.Api.Features.TaxReporting;

/// <summary>The vendor's federal status, in our words.</summary>
internal enum VendorFilingStatus
{
    /// <summary>A status the website does not know. Change nothing.</summary>
    Unrecognized,
    Draft,
    Transmitted,
    Accepted,
    Rejected,

    /// <summary>The vendor no longer holds the record.</summary>
    Deleted,
}
