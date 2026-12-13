using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;

/// <summary>
/// Asks for the answer to each waiting TIN check, and resets checks whose name or SSN has changed.
/// </summary>
internal sealed record RefreshPendingTinChecksJob : IBackgroundJob
{
    public const string RecurringJobId = "tin-refresh-pending";

    public const string Cron = "*/30 * * * *";

    public string JobName => "Refresh Pending TIN Checks";
}
