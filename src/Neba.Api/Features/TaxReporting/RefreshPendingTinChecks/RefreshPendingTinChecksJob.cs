using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;

/// <summary>
/// Asks for the answer to each waiting TIN check, and resets checks whose name or SSN has changed. It recurs only
/// while a check is waiting.
/// </summary>
internal sealed record RefreshPendingTinChecksJob : IBackgroundJob
{
    public const string RecurringJobId = "tin-refresh-pending";

    public const string Cron = "0 */4 * * *";

    public string JobName => "Refresh Pending TIN Checks";
}
