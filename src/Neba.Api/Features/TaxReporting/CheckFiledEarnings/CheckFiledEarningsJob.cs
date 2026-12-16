using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.CheckFiledEarnings;

/// <summary>Daily: marks sent returns whose earnings have changed.</summary>
[NoAutomaticRetry]
internal sealed record CheckFiledEarningsJob : IBackgroundJob
{
    public const string RecurringJobId = "tax-filed-earnings";

    public const string Cron = "0 9 * * *";

    public string JobName => "Check Filed 1099 Earnings";
}
