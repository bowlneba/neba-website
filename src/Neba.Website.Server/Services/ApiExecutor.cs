using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using ErrorOr;

using Humanizer;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Telemetry.Metrics;

using Refit;

namespace Neba.Website.Server.Services;

#pragma warning disable CA1031 // Do not catch general exception types

internal sealed class ApiExecutor(
    IStopwatchProvider stopwatchProvider,
    NavigationManager navigationManager,
    ILogger<ApiExecutor> logger)
{
    /// <summary>Marks the generic error of a plain 403.</summary>
    public const string PermissionRefusalKey = "PermissionRefusal";

    private static readonly ActivitySource ActivitySource = new("Neba.Website.Server");

    public async Task<ErrorOr<TResponse>> ExecuteAsync<TResponse>(
        string apiName,
        string operationName,
        Func<CancellationToken, Task<IApiResponse<TResponse>>> apiCall,
        CancellationToken cancellationToken = default)
    {
        using var activity = ActivitySource.StartActivity(
            $"{apiName}.{operationName}",
            ActivityKind.Client
        );

        activity?.SetTag("code.function", operationName);
        activity?.SetTag("code.namespace", apiName);
        activity?.SetTag(ApiMetricTagNames.ApiName, apiName);
        activity?.SetTag(ApiMetricTagNames.OperationName, operationName);

        ApiMetrics.RecordApiCall(apiName, operationName);
        var startTimestamp = stopwatchProvider.GetTimestamp();

        try
        {
            var response = await apiCall(cancellationToken);

            // A success status with a null/empty body is a transient failure mode, not a real
            // deserialization bug - observed correlated with IHttpClientFactory rotating out a
            // pooled connection mid-response, truncating the body while the status line had
            // already arrived. Polly's standard resilience handler can't catch this (it only
            // inspects status codes/exceptions, before Refit ever attempts to deserialize), so
            // retry once here rather than surfacing a one-off truncated response to the user.
            //
            // Scoped to GET only: a POST/PUT/PATCH/DELETE can have already succeeded server-side
            // (e.g. a resource was created) before the response body was truncated. Retrying a
            // non-idempotent call risks re-submitting it and creating a duplicate - safer to
            // surface the deserialization failure to the caller than to risk a double write.
            if (response.IsSuccessStatusCode && response.Content is null && response.RequestMessage?.Method == HttpMethod.Get)
            {
                logger.LogRetryingNullContentResponse(apiName, operationName);
                ApiMetrics.RecordNullContentRetry(apiName, operationName);
                response = await apiCall(cancellationToken);
            }

            var duration = stopwatchProvider.GetElapsedTime(startTimestamp).TotalMilliseconds;

            activity?.SetTag("http.status_code", (int?)response.StatusCode);

            return response.IsSuccessStatusCode
                ? HandleSuccessResponse(apiName, operationName, response, activity, duration)
                : HandleErrorResponse(apiName, operationName, response, duration);
        }
        catch (ApiException ex)
        {
            return HandleException<TResponse>(
                apiName,
                operationName,
                startTimestamp,
                activity,
                ex,
                (int?)ex.StatusCode
            );
        }
        catch (HttpRequestException ex)
        {
            return HandleException<TResponse>(
                apiName,
                operationName,
                startTimestamp,
                activity,
                ex,
                httpStatusCode: null
            );
        }
        catch (TaskCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            var duration = stopwatchProvider.GetElapsedTime(startTimestamp).TotalMilliseconds;
            ApiMetrics.RecordError(apiName, operationName, duration, "OperationCanceled");
            activity?.SetStatus(ActivityStatusCode.Error, "Operation canceled by caller.");

            logger.LogApiCancelled(
                apiName,
                operationName,
                duration
            );

            return Error.Failure($"{apiName}.{operationName}.Cancelled", "Request was canceled.");
        }
        catch (TaskCanceledException ex)
        {
            return HandleException<TResponse>(
                apiName,
                operationName,
                startTimestamp,
                activity,
                ex,
                httpStatusCode: null
            );
        }
        catch (Exception ex)
        {
            return HandleException<TResponse>(
                apiName,
                operationName,
                startTimestamp,
                activity,
                ex,
                httpStatusCode: null
            );
        }
    }

    /// <summary>
    /// Executes an API call that returns no response body (e.g. a 204 delete), reusing the generic
    /// overload's activity/metrics/error-mapping logic via a thin <see cref="IApiResponse{T}"/> adapter.
    /// </summary>
    public Task<ErrorOr<Success>> ExecuteAsync(
        string apiName,
        string operationName,
        Func<CancellationToken, Task<IApiResponse>> apiCall,
        CancellationToken cancellationToken = default)
        => ExecuteAsync<Success>(
            apiName,
            operationName,
            async ct => new SuccessApiResponse(await apiCall(ct)),
            cancellationToken);

    private ErrorOr<TResponse> HandleSuccessResponse<TResponse>(
        string apiName,
        string operationName,
        IApiResponse<TResponse> response,
        Activity? activity,
        double duration)
    {
        if (response.Content is not null)
        {
            ApiMetrics.RecordSuccess(apiName, operationName, duration);

            activity?.SetStatus(ActivityStatusCode.Ok);

            return response.Content;
        }

        // Handle null content on success status as a deserialization error
        const string errorType = "DeserializationFailed";
        ApiMetrics.RecordError(apiName, operationName, duration, errorType, (int?)response.StatusCode);

        activity?.SetTag("error.type", "DeserializationFailed");
        activity?.SetTag("error.message", "Response content was null despite success status.");
        activity?.SetStatus(ActivityStatusCode.Error, "Deserialization failed: null content on success response.");

        logger.LogDeserializationFailed(
            apiName,
            operationName,
            (int)response.StatusCode.GetValueOrDefault(),
            duration
        );

        return Error.Failure(
            $"{apiName}.{operationName}.DeserializationFailed",
            "API call succeeded but response content was null, indicating a deserialization failure."
        );
    }

    private ErrorOr<TResponse> HandleErrorResponse<TResponse>(
        string apiName,
        string operationName,
        IApiResponse<TResponse> response,
        double duration)
    {
        var statusCode = (int)response.StatusCode.GetValueOrDefault();
        var errorType = $"HttpError_{statusCode}";
        ApiMetrics.RecordError(apiName, operationName, duration, errorType, (int?)response.StatusCode);

        logger.LogApiError(
            apiName,
            operationName,
            statusCode,
            duration
        );

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return Error.NotFound(
                $"{apiName}.{operationName}.NotFound",
                "The requested resource was not found.");
        }

        // BearerTokenHandler already attempted a silent token refresh before this response reached
        // us (see BearerTokenHandler.SendAsync) - a 401 surviving that means the session is truly
        // dead (refresh token expired or revoked), not a transient auth hiccup. The auth cookie's
        // own sliding expiration can otherwise leave the UI looking "logged in" long after the
        // underlying token pair stopped working, so force a real sign-out here instead of letting
        // the caller show a generic, confusing error on the next action.
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            navigationManager.NavigateTo("/account/logout", forceLoad: true);

            return Error.Unauthorized(
                $"{apiName}.{operationName}.Unauthorized",
                "Your session has expired. Please log in again.");
        }

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return TooManyRequestsError(apiName, operationName, response);
        }

        // A 403 a fresh two-factor code would fix. Every other 403 falls through to the generic handling below.
        return response.StatusCode == HttpStatusCode.Forbidden
            && response.HasResponseError(out var forbidden)
            && ReadProblemCode(forbidden.Content) == AuthenticationMethods.RecentCodeRequiredProblemCode
            ? Error.Forbidden(
                AuthenticationMethods.RecentCodeRequiredProblemCode,
                TryExtractErrorDetail(forbidden.Content).Detail ?? "This action needs a recent two-factor code.")
            : ReasonedError(apiName, operationName, response);
    }

    private static Error TooManyRequestsError<TResponse>(
        string apiName,
        string operationName,
        IApiResponse<TResponse> response)
    {
        // The API's own wait time, when it sends one: its limits run from seconds to minutes.
        var retryAfter = response.HasResponseError(out var limited) ? limited.Headers?.RetryAfter?.Delta : null;

        return Error.Failure(
            $"{apiName}.{operationName}.TooManyRequests",
            retryAfter is { } wait && wait > TimeSpan.Zero
                ? $"Too many tries. Try again in {wait.Humanize()}."
                : "Too many tries. Wait a moment and try again.");
    }

    private Error ReasonedError<TResponse>(
        string apiName,
        string operationName,
        IApiResponse<TResponse> response)
    {
        var statusCode = (int)response.StatusCode.GetValueOrDefault();

        // 4xx: the server has already produced a human-readable reason (validation failure,
        // conflict, etc.) - surface it instead of a bare status code. 5xx stays generic so we
        // never leak internal details to the user.
        var (detail, fieldErrors) = statusCode is >= 400 and < 500 && response.HasResponseError(out var responseError)
            ? TryExtractErrorDetail(responseError.Content)
            : (null, []);

        if (detail is not null)
        {
            // The flattened description stays the same, so callers that only show it are unaffected.
            // Callers that need to put each message next to its field read the named errors from the metadata.
            var metadata = fieldErrors.Count > 0
                ? new Dictionary<string, object> { [ApiFieldErrorExtensions.MetadataKey] = fieldErrors }
                : null;

            return statusCode == StatusCodes.Status409Conflict
                ? Error.Conflict($"{apiName}.{operationName}.Conflict", detail, metadata)
                : Error.Validation($"{apiName}.{operationName}.Validation", detail, metadata);
        }

        return Error.Failure(
            $"{apiName}.{operationName}.HttpError",
            "An unexpected error occurred. Please try again.",
            response.StatusCode == HttpStatusCode.Forbidden
                ? new Dictionary<string, object> { [PermissionRefusalKey] = true }
                : null
        );
    }

    private ErrorOr<TResponse> HandleException<TResponse>(
        string apiName,
        string operationName,
        long startTimestamp,
        Activity? activity,
        Exception ex,
        int? httpStatusCode)
    {
        var duration = stopwatchProvider.GetElapsedTime(startTimestamp).TotalMilliseconds;
        var errorType = ex.GetType().Name;

        ApiMetrics.RecordError(apiName, operationName, duration, errorType, httpStatusCode);

        // Stryker disable once NullCoalescing : activity is null in tests (no ActivitySource); tag mutations are untestable
        activity?.SetTag("error.type", ex.GetType().FullName ?? ex.GetType().Name);
        activity?.SetTag("error.message", ex.Message);
        activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

        if (httpStatusCode.HasValue)
        {
            activity?.SetTag(ApiMetricTagNames.HttpStatusCode, httpStatusCode.Value);
        }

        logger.LogApiException(
            apiName,
            operationName,
            duration,
            ex
        );

        var detail = ex is ApiException apiException && httpStatusCode is >= 400 and < 500
            ? TryExtractErrorDetail(apiException.Content).Detail
            : null;

        return Error.Failure($"{apiName}.{operationName}.Exception", detail ?? ex.Message);
    }

    /// <summary>Reads the machine-readable problem code from an API error body, or null when there is none.</summary>
    private string? ReadProblemCode(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ProblemDetailsPayload>(content, JsonSerializerOptions.Web)?.Code;
        }
        catch (JsonException ex)
        {
            logger.LogErrorDetailUnparseable(ex);
            return null;
        }
    }

    /// <summary>
    /// Pulls a human-readable message, and the named errors, out of the API's RFC 9457 <c>ProblemDetails</c> body
    /// (<c>{ "detail": ..., "errors": [{ "name": ..., "reason": "..." }] }</c> - FastEndpoints'
    /// <c>ErrOpts.UseProblemDetails()</c>). The message prefers the flattened validation/conflict reasons over the
    /// generic "detail" text. Returns a null message on anything that doesn't parse, so callers can fall back to a
    /// generic message instead of showing raw JSON.
    /// </summary>
    private (string? Detail, IReadOnlyList<ApiFieldError> FieldErrors) TryExtractErrorDetail(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return (null, []);
        }

        try
        {
            var payload = JsonSerializer.Deserialize<ProblemDetailsPayload>(content, JsonSerializerOptions.Web);

            var errors = payload?.Errors?
                .Where(error => !string.IsNullOrWhiteSpace(error.Reason))
                .ToList() ?? [];

            IReadOnlyList<ApiFieldError> fieldErrors = [.. errors
                .Where(error => !string.IsNullOrWhiteSpace(error.Name))
                .Select(error => new ApiFieldError(error.Name, error.Reason))];

            if (errors.Count > 0)
            {
                return (string.Join(" ", errors.Select(error => error.Reason)), fieldErrors);
            }

            return (string.IsNullOrWhiteSpace(payload?.Detail) ? null : payload.Detail, fieldErrors);
        }
        catch (JsonException ex)
        {
            logger.LogErrorDetailUnparseable(ex);
            return (null, []);
        }
    }

    private sealed record ProblemDetailsPayload(string? Detail, string? Code, List<ProblemDetailsError>? Errors);

    private sealed class ProblemDetailsError
    {
        public string Name { get; init; } = string.Empty;

        public string Reason { get; init; } = string.Empty;
    }

    /// <summary>
    /// Adapts a bodyless <see cref="IApiResponse"/> to <see cref="IApiResponse{Success}"/> so the
    /// non-generic <see cref="ExecuteAsync(string, string, Func{CancellationToken, Task{IApiResponse}}, CancellationToken)"/>
    /// overload can reuse the generic overload's activity/metrics/error-mapping logic verbatim.
    /// </summary>
    internal sealed class SuccessApiResponse(IApiResponse inner) : IApiResponse<Success>
    {
        public Success Content => Result.Success;
        public bool HasContent => inner.IsSuccessStatusCode;
        public bool IsSuccessfulWithContent => inner.IsSuccessStatusCode;
        public HttpResponseHeaders? Headers => inner.Headers;
        public HttpContentHeaders? ContentHeaders => inner.ContentHeaders;
        public bool IsSuccessStatusCode => inner.IsSuccessStatusCode;
        public bool IsSuccessful => inner.IsSuccessful;
        public bool IsReceived => inner.IsReceived;
        public HttpStatusCode? StatusCode => inner.StatusCode;
        public string? ReasonPhrase => inner.ReasonPhrase;
        public HttpRequestMessage? RequestMessage => inner.RequestMessage;
        public Version? Version => inner.Version;
        public ApiExceptionBase? Error => inner.Error;

        public bool HasRequestError([NotNullWhen(true)] out ApiRequestException? error)
            => inner.HasRequestError(out error);

        public bool HasResponseError([NotNullWhen(true)] out ApiException? error)
            => inner.HasResponseError(out error);

        public void Dispose() => inner.Dispose();
    }
}

internal static partial class ApiExecutorLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "API call failed: {ApiName}.{OperationName} returned status {StatusCode} (Duration: {DurationMs}ms)")]
    public static partial void LogApiError(this ILogger<ApiExecutor> logger, string apiName, string operationName, int statusCode, double durationMs);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "API deserialization failed: {ApiName}.{OperationName} returned status {StatusCode} with null content (Duration: {DurationMs}ms)")]
    public static partial void LogDeserializationFailed(this ILogger<ApiExecutor> logger, string apiName, string operationName, int statusCode, double durationMs);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "API call {ApiName}.{OperationName} returned a success status with a null body; retrying once before treating it as a failure")]
    public static partial void LogRetryingNullContentResponse(this ILogger<ApiExecutor> logger, string apiName, string operationName);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "API call cancelled: {ApiName}.{OperationName} (Duration: {DurationMs}ms)")]
    public static partial void LogApiCancelled(this ILogger<ApiExecutor> logger, string apiName, string operationName, double durationMs);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "API call exception: {ApiName}.{OperationName} (Duration: {DurationMs}ms)")]
    public static partial void LogApiException(this ILogger<ApiExecutor> logger, string apiName, string operationName, double durationMs, Exception exception);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "The API error response body was not valid problem details; falling back to a generic message.")]
    public static partial void LogErrorDetailUnparseable(this ILogger<ApiExecutor> logger, Exception exception);
}