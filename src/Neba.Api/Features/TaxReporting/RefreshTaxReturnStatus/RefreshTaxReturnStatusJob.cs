using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;

/// <summary>Settles unknown results, follows sent returns, and fails stuck filings. Recurs only while there is work.</summary>
[NoAutomaticRetry]
internal sealed record RefreshTaxReturnStatusJob : IBackgroundJob
{
    public const string RecurringJobId = "tax-return-status";

    public const string Cron = "0 */4 * * *";

    public string JobName => "Refresh 1099 Status";
}
