using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.OrderRequiredMail;

/// <summary>From January 25: orders mail for every sent email-only return with no consent.</summary>
[NoAutomaticRetry]
internal sealed record OrderRequiredMailJob : IBackgroundJob
{
    public const string RecurringJobId = "tax-required-mail";

    // 9 or 10 AM Eastern, so the January 25 run is on the 25th there.
    public const string Cron = "0 14 * * *";

    public string JobName => "Order Required 1099 Mail";
}
