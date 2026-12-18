using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

using Audit.Core;
using Audit.WebApi;

using FastEndpoints;

using Neba.Api.Compliance;

namespace Neba.Api.Auditing;

/// <summary>
/// Replaces the raw request/response body Audit.WebApi's <see cref="AuditMiddleware"/> captures
/// with a scrubbed projection, keyed off the FastEndpoints request/response DTO types for the
/// endpoint that handled the request. Bodies that can't be mapped to a known DTO type (or fail to
/// deserialize) are dropped rather than stored unscrubbed — fail closed on PII.
/// </summary>
internal sealed class ApiAuditPayloadScrubbingAction(IHttpContextAccessor httpContextAccessor, ILogger<ApiAuditPayloadScrubbingAction> logger)
{
    private static readonly JsonSerializerOptions DeserializationOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public void OnEventSaving(AuditScope scope) => Scrub(scope.Event);

    internal void Scrub(AuditEvent auditEvent)
    {
        if (auditEvent is not AuditEventWebApi apiEvent)
        {
            return;
        }

        var endpointDefinition = httpContextAccessor.HttpContext?.GetEndpoint()?.Metadata.GetMetadata<EndpointDefinition>();

        ScrubBody(apiEvent.Action.RequestBody, endpointDefinition?.ReqDtoType);
        ScrubBody(apiEvent.Action.ResponseBody, endpointDefinition?.ResDtoType);
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Audit scrubbing must never fail the request; an unscrubbable body is dropped, not stored raw.")]
    private void ScrubBody(BodyContent? body, Type? dtoType)
    {
        // An event is saved when the request starts and again when it ends, so this runs twice on one request body.
        // A scrubbed body has lost its private values and cannot be read as the DTO again.
        if (body is null || body.Value is ScrubbedBody)
        {
            return;
        }

        if (dtoType is null || body.Value is null or "")
        {
            body.Value = null;
            return;
        }

        try
        {
            // Audit.WebApi captures JSON bodies either as a raw string or as an already-deserialized
            // object graph (e.g. Dictionary<string, object>) depending on content handling — round-trip
            // through JSON so both shapes bind onto the endpoint's actual request/response DTO type.
            var json = body.Value as string ?? JsonSerializer.Serialize(body.Value);
            var instance = JsonSerializer.Deserialize(json, dtoType, DeserializationOptions);
            body.Value = instance is null ? null : new ScrubbedBody(AuditPayloadScrubber.Scrub(instance));
        }
        catch (Exception exception)
        {
            logger.LogAuditBodyScrubFailed(dtoType, exception);
            body.Value = null;
        }
    }

    // Marks a body as already scrubbed.
    private sealed class ScrubbedBody(IReadOnlyDictionary<string, object?> values)
        : Dictionary<string, object?>(values, StringComparer.Ordinal);
}

internal static partial class ApiAuditPayloadScrubbingActionLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Failed to scrub audit body for DTO type {DtoType}; dropping the body from the audit event.")]
    public static partial void LogAuditBodyScrubFailed(
        this ILogger<ApiAuditPayloadScrubbingAction> logger,
        Type dtoType,
        Exception exception);
}