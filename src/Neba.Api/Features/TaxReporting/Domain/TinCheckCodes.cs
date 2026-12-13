using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// Why a TIN check is stuck or did not count. Each is stored, so each is 40 characters or fewer.
/// </summary>
internal static class TinCheckCodes
{
    public const string NoCredit = TinCheckCodeValues.NoCredit;
    public const string RateLimited = TinCheckCodeValues.RateLimited;
    public const string ServiceUnavailable = TinCheckCodeValues.ServiceUnavailable;
    public const string SubmissionRejected = TinCheckCodeValues.SubmissionRejected;
    public const string NameNotSendable = TinCheckCodeValues.NameNotSendable;
    public const string Canceled = TinCheckCodeValues.Canceled;
    public const string NotReceived = TinCheckCodeValues.NotReceived;
    public const string UnknownStatus = TinCheckCodeValues.UnknownStatus;
    public const string Overdue = TinCheckCodeValues.Overdue;
}
