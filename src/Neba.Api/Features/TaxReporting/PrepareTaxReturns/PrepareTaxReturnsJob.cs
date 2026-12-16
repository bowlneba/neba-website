using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

/// <summary>Creates the drafts of one Prepare filing at TaxBandits.</summary>
[NoAutomaticRetry] // A second create could make a second draft.
internal sealed record PrepareTaxReturnsJob(TaxFilingId FilingId) : IBackgroundJob
{
    public string JobName => $"Prepare 1099 drafts ({FilingId})";
}
