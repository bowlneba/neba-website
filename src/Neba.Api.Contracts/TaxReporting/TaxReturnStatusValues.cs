namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The names of a tax return's statuses, as the API sends them.</summary>
public static class TaxReturnStatusValues
{
    /// <summary>A draft is being created.</summary>
    public const string Preparing = "preparing";

    /// <summary>A draft exists and has not been sent.</summary>
    public const string Prepared = "prepared";

    /// <summary>The return is being sent, or the result is not known yet.</summary>
    public const string Filing = "filing";

    /// <summary>The return was sent.</summary>
    public const string Filed = "filed";

    /// <summary>The IRS accepted the return.</summary>
    public const string Accepted = "accepted";

    /// <summary>The IRS rejected the return.</summary>
    public const string Rejected = "rejected";

    /// <summary>TaxBandits refused the return.</summary>
    public const string Error = "error";

    /// <summary>The draft was discarded.</summary>
    public const string Discarded = "discarded";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } =
        [Preparing, Prepared, Filing, Filed, Accepted, Rejected, Error, Discarded];
}
