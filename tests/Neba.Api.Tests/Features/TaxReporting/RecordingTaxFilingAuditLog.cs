using Neba.Api.Auditing;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Tests.Features.TaxReporting;

internal sealed class RecordingTaxFilingAuditLog : ITaxFilingAuditLog
{
    public List<TaxFiling> Filings { get; } = [];
    public List<BowlerId> Overrides { get; } = [];
    public List<(int TaxYear, int Count, decimal Total)> AutomaticMail { get; } = [];
    public List<TaxReturnId> Corrected { get; } = [];

    public Task RecordFilingAsync(TaxFiling filing, CancellationToken cancellationToken)
    {
        Filings.Add(filing);

        return Task.CompletedTask;
    }

    public Task RecordWarningOverrideAsync(TaxFiling filing, BowlerId bowlerId, CancellationToken cancellationToken)
    {
        Overrides.Add(bowlerId);

        return Task.CompletedTask;
    }

    public Task RecordAutomaticMailAsync(TaxForm form, int taxYear, int count, decimal total, CancellationToken cancellationToken)
    {
        AutomaticMail.Add((taxYear, count, total));

        return Task.CompletedTask;
    }

    public Task RecordMarkedCorrectedAsync(TaxReturn taxReturn, CancellationToken cancellationToken)
    {
        Corrected.Add(taxReturn.Id);

        return Task.CompletedTask;
    }
}
