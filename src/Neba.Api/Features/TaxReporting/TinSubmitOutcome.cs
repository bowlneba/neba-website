namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// How a send ended. NotSent means it was certainly never processed; Unknown means it may have been.
/// </summary>
internal enum TinSubmitOutcome
{
    Accepted,
    Rejected,
    NoCredit,
    RateLimited,
    NameNotSendable,
    NotSent,
    Unknown,
}
