using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.PollConsent;

/// <summary>Daily: asks who has agreed to get their copy online.</summary>
[NoAutomaticRetry]
internal sealed record PollConsentJob : IBackgroundJob
{
    public const string RecurringJobId = "tax-consent-poll";

    public const string Cron = "0 12 * * *";

    public string JobName => "Poll 1099 Consent";
}
