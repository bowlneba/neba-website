using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

/// <summary>Sends the drafts stamped with one File filing.</summary>
[NoAutomaticRetry] // Never send again until TaxBandits says what happened.
internal sealed record FileTaxReturnsJob(TaxFilingId FilingId) : IBackgroundJob
{
    public string JobName => $"File 1099 returns ({FilingId})";
}
