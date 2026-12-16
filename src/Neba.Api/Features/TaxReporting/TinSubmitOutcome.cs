namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// How a send ended. NotSent means it was certainly never processed; Unknown means it may have been.
/// </summary>
internal enum TinSubmitOutcome
{
    Accepted,
    Rejected,
    NoCredit,

    /// <summary>TaxBandits has locked the SSN after too many failed checks.</summary>
    NoTriesLeft,
    RateLimited,
    NameNotSendable,
    NotSent,

    /// <summary>This bowler's request could not be built, so nothing was sent. Other bowlers may still go.</summary>
    NotPrepared,
    Unknown,
}