namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// The names of a bowler's TIN statuses, as the API sends them. The website shares these.
/// </summary>
public static class TinStatusValues
{
    /// <summary>No SSN is on file, so nothing can be checked.</summary>
    public const string NoSsn = "noSsn";

    /// <summary>The name and SSN have not been checked.</summary>
    public const string Unverified = "unverified";

    /// <summary>A check is waiting for an answer.</summary>
    public const string Pending = "pending";

    /// <summary>The IRS matched the name and SSN.</summary>
    public const string Verified = "verified";

    /// <summary>Staff marked the name and SSN as verified.</summary>
    public const string ManuallyVerified = "manuallyVerified";

    /// <summary>The name and SSN did not match, or could not be sent.</summary>
    public const string Failed = "failed";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } =
        [NoSsn, Unverified, Pending, Verified, ManuallyVerified, Failed];
}
