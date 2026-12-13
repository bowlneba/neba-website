namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// Why a TIN check is stuck or did not count.
/// </summary>
public static class TinCheckCodeValues
{
    /// <summary>TaxBandits refused the request for lack of credit.</summary>
    public const string NoCredit = "NoCredit";

    /// <summary>TaxBandits was limiting requests.</summary>
    public const string RateLimited = "RateLimited";

    /// <summary>TaxBandits could not be reached.</summary>
    public const string ServiceUnavailable = "ServiceUnavailable";

    /// <summary>TaxBandits refused the request.</summary>
    public const string SubmissionRejected = "SubmissionRejected";

    /// <summary>The name cannot be written the way TaxBandits takes it.</summary>
    public const string NameNotSendable = "NameNotSendable";

    /// <summary>TaxBandits canceled the request.</summary>
    public const string Canceled = "Canceled";

    /// <summary>TaxBandits has no record of the request.</summary>
    public const string NotReceived = "NotReceived";

    /// <summary>TaxBandits reported a status the website does not know.</summary>
    public const string UnknownStatus = "UnknownStatus";

    /// <summary>No answer has arrived in the expected time.</summary>
    public const string Overdue = "Overdue";
}
