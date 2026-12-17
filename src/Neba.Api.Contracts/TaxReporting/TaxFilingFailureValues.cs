namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Why a filing action failed.</summary>
public static class TaxFilingFailureValues
{
    /// <summary>TaxBandits could not be reached. Earlier calls of the same action may have gone through.</summary>
    public const string NotSent = "notSent";

    /// <summary>Not enough TaxBandits credit.</summary>
    public const string NoCredit = "noCredit";

    /// <summary>TaxBandits was limiting requests.</summary>
    public const string RateLimited = "rateLimited";

    /// <summary>TaxBandits refused the whole request.</summary>
    public const string Refused = "refused";

    /// <summary>The result is not known yet. The website is checking.</summary>
    public const string ResultUnknown = "resultUnknown";

    /// <summary>The action did not finish in time.</summary>
    public const string TimedOut = "timedOut";

    /// <summary>The action held no person or two-factor proof.</summary>
    public const string NotAuthorized = "notAuthorized";

    /// <summary>A draft changed after the File request, so nothing was sent for it.</summary>
    public const string OutOfDate = "outOfDate";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } =
        [NotSent, NoCredit, RateLimited, Refused, ResultUnknown, TimedOut, NotAuthorized, OutOfDate];
}