using System.Collections.Frozen;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

using Audit.Core;
using Audit.EntityFramework;

using Neba.Api.Compliance;
using Neba.Api.Identity;

namespace Neba.Api.Auditing;

internal sealed class AuditEnrichmentAction(
    IHttpContextAccessor httpContextAccessor,
    ILogger<AuditEnrichmentAction> logger)
{
    public void OnEventSaving(AuditScope scope) => Enrich(scope.Event);

    internal void Enrich(AuditEvent auditEvent)
    {
        // Constructed manually rather than injecting ICurrentUserService: this action is
        // registered as a singleton (Audit.Core custom actions live for the app's lifetime),
        // but ICurrentUserService is scoped, so it can't be a constructor dependency here.
        // CurrentUserService itself only wraps IHttpContextAccessor, which is safe to hold as a
        // singleton, so constructing it per-event has no lifetime issue.
        var currentUser = new CurrentUserService(httpContextAccessor);

        auditEvent.CustomFields["ActorId"] = currentUser.ActorId;
        auditEvent.CustomFields["CorrelationId"] =
            AmbientCorrelationContext.CorrelationId
            ?? Activity.Current?.TraceId.ToString()
            ?? httpContextAccessor.HttpContext?.TraceIdentifier
            ?? "none";

        if (auditEvent is not AuditEventEntityFramework efEvent)
        {
            return;
        }

        // Only opted-in entity types produce entries, so every entry here is scrubbed. This runs on
        // every write of the event, not only the first: after a save, Audit.NET writes
        // database-generated values back onto the entries.
        foreach (var entry in efEvent.EntityFrameworkEvent.Entries)
        {
            Scrub(entry);
        }

        // Exception text can quote stored values, so only the interceptor's summary is kept.
        if (efEvent.EntityFrameworkEvent.ErrorMessage is not null)
        {
            efEvent.EntityFrameworkEvent.ErrorMessage =
                efEvent.CustomFields.TryGetValue(AuditFailureSummary.FieldName, out var summary)
                    ? summary?.ToString()
                    : AuditEntryScrubber.Redacted;
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Audit scrubbing must never fail the save; an entry that cannot be classified loses its values.")]
    private void Scrub(EventEntry entry)
    {
        try
        {
            var columns = entry.GetEntry() is { } tracked
                ? AuditColumnClassification.For(tracked.Metadata)
                : FrozenDictionary<string, AuditSensitivity>.Empty;

            AuditEntryScrubber.Apply(entry, columns);
        }
        catch (Exception exception)
        {
            logger.LogAuditEntryScrubFailed(exception, entry.Name);
            AuditEntryScrubber.Apply(entry, FrozenDictionary<string, AuditSensitivity>.Empty);
        }
    }
}

internal static partial class AuditEnrichmentActionLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Failed to classify the audit entry for {EntityName}; its values were redacted.")]
    public static partial void LogAuditEntryScrubFailed(
        this ILogger<AuditEnrichmentAction> logger,
        Exception exception,
        string entityName);
}