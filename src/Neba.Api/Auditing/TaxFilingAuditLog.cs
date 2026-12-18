using Audit.Core;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Auditing;

/// <summary>
/// One event per filing action: form, year, count and, for the 1099-MISC, total. The actor and correlation id are added by
/// AuditEnrichmentAction. Never a name, address, SSN or reason.
/// </summary>
internal interface ITaxFilingAuditLog
{
    /// <summary>Tax:Prepare, Tax:File, Tax:Discard or Tax:Mail, from the filing's kind.</summary>
    Task RecordFilingAsync(TaxFiling filing, CancellationToken cancellationToken);

    Task RecordWarningOverrideAsync(TaxFiling filing, BowlerId bowlerId, CancellationToken cancellationToken);

    Task RecordAutomaticMailAsync(TaxForm form, int taxYear, int count, decimal total, CancellationToken cancellationToken);

    Task RecordMarkedCorrectedAsync(TaxReturn taxReturn, CancellationToken cancellationToken);
}

internal sealed class TaxFilingAuditLog(IAuditScopeFactory auditScopeFactory, TimeProvider clock)
    : ITaxFilingAuditLog
{
    public Task RecordFilingAsync(TaxFiling filing, CancellationToken cancellationToken)
    {
        var eventType = EventTypeOf(filing.Kind);

        return WriteAsync(
            eventType,
            new
            {
                FilingId = filing.Id.ToString(),
                Form = filing.Form.Name,
                filing.TaxYear,
                Count = filing.ReturnCount,
                Total = TotalFor(filing.Form, filing.TotalAmount),
                At = filing.RequestedAtUtc,
            },
            cancellationToken);
    }

    public Task RecordWarningOverrideAsync(TaxFiling filing, BowlerId bowlerId, CancellationToken cancellationToken)
        => WriteAsync(
            "Tax:WarningOverride",
            new
            {
                FilingId = filing.Id.ToString(),
                Form = filing.Form.Name,
                filing.TaxYear,
                BowlerId = bowlerId.ToString(),
                At = filing.RequestedAtUtc,
            },
            cancellationToken);

    public Task RecordAutomaticMailAsync(
        TaxForm form, int taxYear, int count, decimal total, CancellationToken cancellationToken)
        => WriteAsync(
            "Tax:Mail",
            new { Form = form.Name, TaxYear = taxYear, Count = count, Total = TotalFor(form, total), At = clock.GetUtcNow() },
            cancellationToken);

    public Task RecordMarkedCorrectedAsync(TaxReturn taxReturn, CancellationToken cancellationToken)
        => WriteAsync(
            "Tax:MarkCorrected",
            new
            {
                ReturnId = taxReturn.Id.ToString(),
                Form = taxReturn.Form.Name,
                taxReturn.TaxYear,
                BowlerId = taxReturn.BowlerId.ToString(),
                At = taxReturn.CorrectedAtUtc,
            },
            cancellationToken);

    // 1099-NEC pay is private financial data: the event keeps form, year and count, never the money.
    private static decimal? TotalFor(TaxForm form, decimal total)
        => form == TaxForm.Nec1099 ? null : total;

    private static string EventTypeOf(TaxFilingKind kind)
        => kind switch
        {
            _ when kind == TaxFilingKind.Prepare => "Tax:Prepare",
            _ when kind == TaxFilingKind.File => "Tax:File",
            _ when kind == TaxFilingKind.Discard => "Tax:Discard",
            _ => "Tax:Mail",
        };

    private async Task WriteAsync(string eventType, object fields, CancellationToken ct)
    {
        await using var scope = await auditScopeFactory.CreateAsync(
            new AuditScopeOptions { EventType = eventType, ExtraFields = fields, IsCreateAndSave = true },
            ct);
    }
}