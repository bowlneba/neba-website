using Audit.Core;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Auditing;

/// <summary>What a write did to a bowler's stored SSN.</summary>
internal enum BowlerSsnChange
{
    Added,
    Replaced
}

/// <summary>
/// Records each SSN write: who (the ambient actor), when, and which bowler. Never the value, ciphertext or hash.
/// <c>BowlerSsn</c> is not change-audited, so this is its only audit trail.
/// </summary>
internal interface IBowlerSsnAuditLog
{
    Task RecordWrittenAsync(BowlerId bowlerId, BowlerSsnChange change, CancellationToken cancellationToken);
}

internal sealed class BowlerSsnAuditLog(IAuditScopeFactory auditScopeFactory)
    : IBowlerSsnAuditLog
{
    internal const string EventType = "Pii:BowlerSsnWritten";

    public async Task RecordWrittenAsync(BowlerId bowlerId, BowlerSsnChange change, CancellationToken cancellationToken)
    {
        // Saved at once through the global data provider (the default table). AuditEnrichmentAction adds ActorId
        // and CorrelationId; ResilientAuditDataProvider turns a storage failure into a warning.
        await using var scope = await auditScopeFactory.CreateAsync(
            new AuditScopeOptions
            {
                EventType = EventType,
                ExtraFields = new { BowlerId = bowlerId.ToString(), Change = change.ToString() },
                IsCreateAndSave = true
            },
            cancellationToken);
    }
}
