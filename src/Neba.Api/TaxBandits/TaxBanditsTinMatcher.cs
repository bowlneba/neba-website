using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.Extensions.Options;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;

namespace Neba.Api.TaxBandits;

/// <summary>
/// TIN matching on TaxBandits' API 1.7.3. Never records a request or reply body, and never looks a recipient up by TIN.
/// </summary>
internal sealed class TaxBanditsTinMatcher(
    IHttpClientFactory clients, TaxBanditsTokenProvider tokens, IEncryptor<BowlerPii> encryptor,
    IOptions<TaxBanditsSettings> options, TaxBanditsHosts hosts, ILogger<TaxBanditsTinMatcher> logger) : ITinMatcher
{
    private const int PageSize = 100;
    private const int MaxPages = 10;
    private const string SubmitOperation = "Submit";
    private const string ExpiredTokenError = "AUTH-100018";
    private const string NoCreditError = "CreditsNotSufficient";
    private const string LockedTinError = "F72-100005";

    [SuppressMessage("Design", "CA1031", Justification = "Every failure becomes our own outcome; no vendor text or request data may travel.")]
    public async Task<TinSubmitResult> SubmitAsync(Guid requestId, Name name, Encrypted<BowlerPii> ssn, CancellationToken ct)
    {
        if (!TaxBanditsName.TryFormat(name, out var wireName))
        {
            return new(TinSubmitOutcome.NameNotSendable);
        }

        var token = await ReadTokenAsync(ct);

        if (token is null)
        {
            return new(TinSubmitOutcome.NotSent);
        }

        var body = await PrepareAsync(requestId, wireName, ssn, ct);

        if (body is null)
        {
            return new(TinSubmitOutcome.NotPrepared);
        }

        using var request = CreateRequest(HttpMethod.Post, "TINMatchingRecipients/Request", token);
        request.Content = JsonContent.Create(body, options: TaxBanditsJson.Options);

        try
        {
            using var response = await Client.SendAsync(request, ct);

            return await ReadSubmitAsync(response, requestId, ct);
        }
        catch (HttpRequestException exception) when (exception.HttpRequestError
            is HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError or HttpRequestError.SecureConnectionError)
        {
            logger.LogTaxBanditsCallFailed(SubmitOperation, exception.HttpRequestError.ToString());

            return new(TinSubmitOutcome.NotSent);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogTaxBanditsCallFailed(SubmitOperation, exception.GetType().Name);

            return new(TinSubmitOutcome.Unknown);
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "Every failure becomes NotSent; no vendor text or request data may travel.")]
    private async Task<string?> ReadTokenAsync(CancellationToken ct)
    {
        try
        {
            var token = await tokens.GetAsync(ct);

            return token.IsError ? null : token.Value;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogTaxBanditsCallFailed("Token", exception.GetType().Name);

            return null;
        }
    }

    // The SSN is decrypted here and nowhere else, just before the send. A failure means nothing was sent.
    [SuppressMessage("Design", "CA1031", Justification = "Every failure becomes NotPrepared; no request data may travel.")]
    private async Task<SubmitRequest?> PrepareAsync(
        Guid requestId, string wireName, Encrypted<BowlerPii> ssn, CancellationToken ct)
    {
        try
        {
            var digits = await encryptor.DecryptAsync(ssn, ct);

            return new SubmitRequest
            {
                TINMatchingDetails = new SubmitDetails
                {
                    Recipients =
                    [
                        new Recipient
                        {
                            SequenceId = requestId.ToString("D"),
                            Name = wireName,
                            IsForeign = false,
                            TINType = digits[0] == '9' ? "ITIN" : "SSN",
                            TIN = $"{digits[..3]}-{digits[3..5]}-{digits[5..]}",
                        },
                    ],
                },
            };
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogTaxBanditsCallFailed("Prepare", exception.GetType().Name);

            return null;
        }
    }

    private async Task<TinSubmitResult> ReadSubmitAsync(HttpResponseMessage response, Guid requestId, CancellationToken ct)
    {
        var status = (int)response.StatusCode;

        switch (status)
        {
            case StatusCodes.Status401Unauthorized:
                tokens.Drop();
                return new(TinSubmitOutcome.NotSent);
            case StatusCodes.Status402PaymentRequired:
                return new(TinSubmitOutcome.NoCredit);
            case StatusCodes.Status429TooManyRequests:
                return new(TinSubmitOutcome.RateLimited);
            case StatusCodes.Status408RequestTimeout or >= StatusCodes.Status500InternalServerError:
                return new(TinSubmitOutcome.Unknown);
            default:
                break;
        }

        SubmitResponse? body = null;

        try
        {
            body = await response.Content.ReadFromJsonAsync<SubmitResponse>(TaxBanditsJson.Options, ct);
        }
        catch (JsonException)
        {
            // Not the exception: its message can quote the body.
            logger.LogTaxBanditsCallFailed(SubmitOperation, nameof(JsonException));
        }

        var id = requestId.ToString("D");
        var refused = body?.TINMatchingRecords?.ErrorRecords?.FirstOrDefault(record => record.SequenceId == id)?.Errors
            ?? body?.Errors
            ?? [];

        foreach (var error in refused)
        {
            logger.LogTaxBanditsError(SubmitOperation, status, error.Id);
        }

        if (refused.Any(error => error.Id == ExpiredTokenError))
        {
            tokens.Drop();

            return new(TinSubmitOutcome.NotSent);
        }

        if (refused.Any(error => error.Id == NoCreditError))
        {
            return new(TinSubmitOutcome.NoCredit);
        }

        if (refused.Any(error => error.Id == LockedTinError))
        {
            return new(TinSubmitOutcome.NoTriesLeft);
        }

        if (!response.IsSuccessStatusCode)
        {
            return new(TinSubmitOutcome.Rejected);
        }

        var accepted = body?.TINMatchingRecords?.SuccessRecords?.FirstOrDefault(record => record.SequenceId == id);

        var unaccepted = refused.Length > 0 ? TinSubmitOutcome.Rejected : TinSubmitOutcome.Unknown;

        return accepted?.RecordId is { } recordId && body!.SubmissionId is { } submissionId
            ? new(
                TinSubmitOutcome.Accepted,
                submissionId,
                recordId,
                TaxBanditsStatus.Map(accepted.Status),
                accepted.NumOfAttemptsRmng)
            : new(unaccepted);
    }

    public async Task<TinStatusResult> GetStatusAsync(string submissionId, string recordId, CancellationToken ct)
    {
        var path = "TINMatchingRecipients/Status"
            + $"?SubmissionId={Uri.EscapeDataString(submissionId)}&RecordId={Uri.EscapeDataString(recordId)}";
        var (outcome, body) = await GetAsync<ReplyRecord>("Status", path, ct);

        return outcome != TinLookupOutcome.Found ? new(outcome) : ReadStatus(body, recordId);
    }

    private static TinStatusResult ReadStatus(ReplyRecord? body, string recordId)
        => body?.RecordId == recordId
            ? new(TinLookupOutcome.Found, TaxBanditsStatus.Map(body.Status))
            : new(TinLookupOutcome.Unavailable);

    public async Task<TinLookupResult> FindAsync(Guid requestId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        // TaxBandits lists requests one business at a time and does not say which business is the default, so search all.
        var (outcome, body) = await GetAsync<BusinessListResponse>("Business", $"Business/List?Page=1&PageSize={PageSize}", ct);
        var ids = body?.Businesses?.Select(business => business.BusinessId).OfType<string>().ToArray() ?? [];

        // An unfinished search must never give a try back.
        if (outcome != TinLookupOutcome.Found || ids.Length == 0 || body!.TotalPages > 1)
        {
            return new(TinLookupOutcome.Unavailable);
        }

        foreach (var businessId in ids)
        {
            var result = await FindInBusinessAsync(businessId, requestId.ToString("D"), from, to, ct);

            if (result.Outcome != TinLookupOutcome.NotFound)
            {
                return result;
            }
        }

        return new(TinLookupOutcome.NotFound);
    }

    private async Task<TinLookupResult> FindInBusinessAsync(
        string businessId, string sequenceId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        for (var page = 1; page <= MaxPages; page++)
        {
            var path = string.Create(
                CultureInfo.InvariantCulture,
                $"TINMatchingRecipients/List?BusinessId={Uri.EscapeDataString(businessId)}&FromDate={from:MM'/'dd'/'yyyy}&ToDate={to:MM'/'dd'/'yyyy}&Page={page}&PageSize={PageSize}");
            var (outcome, body) = await GetAsync<ListResponse>("List", path, ct);

            if (outcome != TinLookupOutcome.Found)
            {
                return new(outcome);
            }

            if (body?.TINMatchingRecords is not { } records)
            {
                return new(TinLookupOutcome.Unavailable);
            }

            var match = records.FirstOrDefault(record => record.SequenceId == sequenceId);

            if (match is not null)
            {
                return match.SubmissionId is null || match.RecordId is null
                    ? new(TinLookupOutcome.Unavailable)
                    : new(TinLookupOutcome.Found, match.SubmissionId, match.RecordId, TaxBanditsStatus.Map(match.Status));
            }

            if (records.Length < PageSize)
            {
                return new(TinLookupOutcome.NotFound);
            }
        }

        // An unfinished search must never give a try back.
        return new(TinLookupOutcome.Unavailable);
    }

    [SuppressMessage("Design", "CA1031", Justification = "A failed read is retried by the status job.")]
    private async Task<(TinLookupOutcome Outcome, T? Body)> GetAsync<T>(string operation, string path, CancellationToken ct)
        where T : class
    {
        try
        {
            var token = await tokens.GetAsync(ct);

            if (token.IsError)
            {
                return (TinLookupOutcome.Unavailable, null);
            }

            using var request = CreateRequest(HttpMethod.Get, path, token.Value);
            using var response = await Client.SendAsync(request, ct);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return (TinLookupOutcome.NotFound, null);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                tokens.Drop();
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogTaxBanditsError(operation, (int)response.StatusCode, null);

                return (TinLookupOutcome.Unavailable, null);
            }

            return (TinLookupOutcome.Found, await response.Content.ReadFromJsonAsync<T>(TaxBanditsJson.Options, ct));
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogTaxBanditsCallFailed(operation, exception.GetType().Name);

            return (TinLookupOutcome.Unavailable, null);
        }
    }

    private HttpClient Client => clients.CreateClient(TaxBanditsConfiguration.ApiClient);

    private HttpRequestMessage CreateRequest(HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, new Uri(hosts.Api, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.TryAddWithoutValidation("Referer", options.Value.ReferenceId);

        return request;
    }
}