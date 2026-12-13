using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;

/// <summary>
/// Sends every unverified reportable bowler of a year to be checked.
/// </summary>
[NoAutomaticRetry] // Staff run it again; a retry would press on against the same refusal.
internal sealed record CheckAllUnverifiedTinsJob(int Year) : IBackgroundJob
{
    public string JobName => $"Check unverified TINs for {Year}";
}
