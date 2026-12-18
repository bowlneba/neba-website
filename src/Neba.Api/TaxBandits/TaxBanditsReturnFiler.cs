using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.Extensions.Options;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Files 1099-MISC and 1099-NEC returns: API 2.0.0, with consent and mailed copies on 1.7.3. Sends each request once, never
/// records a request or reply body, and never calls <c>form1099misc/get</c>, which returns the full TIN.
/// </summary>
internal sealed class TaxBanditsReturnFiler(
    IHttpClientFactory clients, TaxBanditsTokenProvider tokens, IEncryptor<BowlerPii> encryptor,
    TaxBanditsTinTokenizer tokenizer, IOptions<TaxBanditsSettings> options, TaxBanditsHosts hosts,
    ILogger<TaxBanditsReturnFiler> logger) : IInformationReturnFiler
{
    private const string ExpiredTokenError = "AUTH-100018";
    private const string NoCreditError = "CreditsNotSufficient";
    private const string AlreadyTransmittedError = "C00-000138";
    private const string DeletedRecordError = "C00-000108";
    private const string EmptySubmissionError = "C00-000080";
    private const string NotTransmittedText = "not been transmitted";
    private const string SsnChangedError = "SsnChanged";
    private const string NoTokenError = "NoToken";
    private const int RecordsPerQuery = 50; // keeps the query string short
    private const int PageSize = 100;
    private const int MaxPages = 20;

    public bool IsPayerConfigured => options.Value.HasPayer;

    public bool FilesRealReturns => TaxBanditsHosts.For(options.Value.Environment) == TaxBanditsHosts.Live;

    public RecipientNameFormat FormatRecipient(Name name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (!TaxBanditsName.TryFormatParts(name, out var first, out var last))
        {
            return RecipientNameFormat.NotSendable;
        }

        var recipient = RecipientName.Create(first, last, name.Suffix);

        return recipient.IsError ? RecipientNameFormat.TooLong : RecipientNameFormat.Formatted(recipient.Value);
    }

    public async Task<FilerReply<CreatedReturn>> CreateAsync(CreateReturnsRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(request.Returns.Count, CreateReturnsRequest.MaxReturns);

        if (!IsPayerConfigured)
        {
            return new(FilerCallOutcome.NotSent, []);
        }

        List<FilerReturnResult<CreatedReturn>> refused = [];
        var tins = await ReadTinsAsync(request.Returns, refused, ct);

        if (tins is null)
        {
            // Rows already refused stay refused.
            return new(FilerCallOutcome.NotSent, refused);
        }

        if (tins.Count == 0)
        {
            return new(FilerCallOutcome.Completed, refused);
        }

        List<(NewReturn Return, TinDetails Tin)> ready;

        if (tokenizer.IsOn)
        {
            var (tokenizeOutcome, tokenizeError, tokenizedReady) = await TokenizeAsync(tins, refused, ct);

            // No draft was asked for, so even an unreadable tokenize reply leaves nothing to check.
            if (tokenizeOutcome != FilerCallOutcome.Completed)
            {
                var outcome = tokenizeOutcome == FilerCallOutcome.Unknown ? FilerCallOutcome.NotSent : tokenizeOutcome;

                return new(outcome, refused, tokenizeError);
            }

            ready = tokenizedReady;
        }
        else
        {
            ready = [.. tins.Select(tin => (tin.Return, new TinDetails
            {
                Format = "PLAIN_TIN",
                TINType = TinType(tin.Digits),
                TIN = $"{tin.Digits[..3]}-{tin.Digits[3..5]}-{tin.Digits[5..]}",
            }))];
        }

        if (ready.Count == 0)
        {
            return new(FilerCallOutcome.Completed, refused);
        }

        var exchange = await ExchangeAsync(
            "Create", HttpMethod.Post, new Uri(hosts.FilingApi, CreatePath(request.Form)),
            BuildCreate(request.Form, request.TaxYear, ready), ct);
        var reply = ReadReply<CreatedReturn>(
            exchange,
            [.. ready.Select(item => (item.Return.Id, item.Return.Id.ToString()))],
            record => record.SequenceId,
            (id, record, failed) => failed
                ? Refused<CreatedReturn>(id, record)
                : Created(id, exchange.SubmissionId, record.RecordId));

        return reply with { Returns = [.. refused, .. reply.Returns] };
    }

    public async Task<FilerReply<FilerDone>> TransmitAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        var exchange = await ExchangeAsync(
            "Transmit", HttpMethod.Post, new Uri(hosts.FilingApi, "Form1099/transmit"),
            new SubmissionRecordsRequest { SubmissionId = submissionId, RecordIds = RecordIds(returns) }, ct);

        // Said of the whole request, this is not proof about any one record. Only status settles it.
        return exchange.Outcome == FilerCallOutcome.Refused && exchange.Records.Count == 0
            && exchange.Has(AlreadyTransmittedError)
                ? new(FilerCallOutcome.Unknown, [])
                : ReadReply<FilerDone>(exchange, Keys(returns), record => record.RecordId, ReadTransmitted);
    }

    private static FilerReturnResult<FilerDone> ReadTransmitted(TaxReturnId id, WireRecord record, bool failed)
        => failed switch
        {
            false => new(id, FilerReturnOutcome.Done, new FilerDone()),
            true when HasError(record, AlreadyTransmittedError) => new(id, FilerReturnOutcome.AlreadyTransmitted),
            true => Refused<FilerDone>(id, record),
        };

    public async Task<FilerReply<FilerDone>> DeleteAsync(
        TaxForm form, int taxYear, string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        List<FilerReturnResult<FilerDone>> results = [];
        HashSet<TaxReturnId> gone = [];
        FilerReply<FilerDone>? stopped = null;

        foreach (var chunk in returns.Chunk(RecordsPerQuery))
        {
            var exchange = await ExchangeAsync(
                "Delete", HttpMethod.Delete, SubmissionUri("Form1099/delete", submissionId, chunk), null, ct);

            // Said to be gone already, say from TaxBandits' portal. Checked against the list below.
            if (IsGone(exchange, chunk.Length))
            {
                gone.UnionWith(chunk.Select(item => item.Id));
                results.AddRange(chunk.Select(item => Done(item.Id)));

                continue;
            }

            var reply = ReadReply<FilerDone>(
                exchange,
                Keys(chunk),
                record => record.RecordId,
                (id, record, failed) => ReadDeleted(id, record, failed, gone));

            if (reply.Outcome != FilerCallOutcome.Completed)
            {
                // Earlier chunks did delete, so keep their results; the rest read as unknown.
                stopped = reply;

                break;
            }

            results.AddRange(reply.Returns);
        }

        if (results.Count == 0 && stopped is not null)
        {
            return stopped;
        }

        var confirmed = gone.Count == 0 ? results : await ConfirmGoneAsync(form, taxYear, returns, results, gone, ct);

        return new(FilerCallOutcome.Completed, confirmed);
    }

    private static FilerReturnResult<FilerDone> ReadDeleted(
        TaxReturnId id, WireRecord record, bool failed, HashSet<TaxReturnId> gone)
    {
        if (!failed)
        {
            return Done(id);
        }

        if (!SaysGone(record))
        {
            return Refused<FilerDone>(id, record);
        }

        gone.Add(id);

        return Done(id);
    }

    // "Gone" counts only when the list agrees.
    private async Task<List<FilerReturnResult<FilerDone>>> ConfirmGoneAsync(
        TaxForm form, int taxYear, IReadOnlyList<VendorReturn> returns,
        List<FilerReturnResult<FilerDone>> results, HashSet<TaxReturnId> gone, CancellationToken ct)
    {
        var list = await ListAsync(form, taxYear, ct);
        var listed = list.Returns
            .Where(found => found.Filing != VendorFilingStatus.Deleted)
            .Select(found => found.RecordId)
            .ToHashSet(StringComparer.Ordinal);
        var unconfirmed = returns
            .Where(item => gone.Contains(item.Id)
                && (list.Outcome != FilerCallOutcome.Completed || listed.Contains(item.RecordId)))
            .Select(item => item.Id)
            .ToHashSet();

        return
        [
            .. results.Select(result => unconfirmed.Contains(result.Id)
                ? new FilerReturnResult<FilerDone>(result.Id, FilerReturnOutcome.Unknown)
                : result),
        ];
    }

    private static bool SaysGone(WireRecord record)
        => HasError(record, DeletedRecordError) || HasError(record, EmptySubmissionError);

    public async Task<FilerReply<VendorReturnStatus>> GetStatusAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        List<FilerReturnResult<VendorReturnStatus>> results = [];
        Queue<VendorReturn[]> chunks = new(returns.Chunk(RecordsPerQuery));

        while (chunks.TryDequeue(out var chunk))
        {
            var exchange = await ExchangeAsync(
                "Status", HttpMethod.Get, SubmissionUri("Form1099/status", submissionId, chunk), null, ct);

            // The reply does not say which of several is gone, so ask one at a time. Reads are safe to repeat.
            if (chunk.Length > 1 && exchange.Outcome == FilerCallOutcome.Refused
                && exchange.Records.Count == 0 && exchange.Has(DeletedRecordError))
            {
                foreach (var item in chunk)
                {
                    chunks.Enqueue([item]);
                }

                continue;
            }

            var reply = IsGone(exchange, chunk.Length)
                ? new FilerReply<VendorReturnStatus>(
                    FilerCallOutcome.Completed,
                    [.. chunk.Select(item => Gone(item.Id))])
                : ReadReply<VendorReturnStatus>(exchange, Keys(chunk), record => record.RecordId, ReadReturnStatus);

            if (reply.Outcome != FilerCallOutcome.Completed)
            {
                return results.Count == 0 ? reply : new(FilerCallOutcome.Completed, results);
            }

            results.AddRange(reply.Returns);
        }

        return new(FilerCallOutcome.Completed, results);
    }

    private static FilerReturnResult<VendorReturnStatus> ReadReturnStatus(TaxReturnId id, WireRecord record, bool failed)
        => failed switch
        {
            false => new(id, FilerReturnOutcome.Done, ReadStatus(record)),
            true when SaysGone(record) => Gone(id),
            true => Refused<VendorReturnStatus>(id, record),
        };

    public async Task<FilerList> ListAsync(TaxForm form, int taxYear, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(form);

        if (!IsPayerConfigured)
        {
            return new(FilerCallOutcome.NotSent, []);
        }

        List<FoundReturn> found = [];

        for (var page = 1; page <= MaxPages; page++)
        {
            var exchange = await ExchangeAsync(
                "List", HttpMethod.Post, new Uri(hosts.FilingApi, "form1099/list"),
                new ListRequest
                {
                    TaxYear = taxYear.ToString(CultureInfo.InvariantCulture),
                    FormTypes = [FormTypeOf(form)],
                    Business = new ListBusiness { BusinessId = options.Value.PayerBusinessId },
                    Page = page,
                    PageSize = PageSize,
                },
                ct);

            // Observed in the sandbox: an empty list is 404 "No records found", not an empty 200.
            if (exchange.Outcome == FilerCallOutcome.Refused && exchange.Has("C00-000007"))
            {
                return new(FilerCallOutcome.Completed, found);
            }

            if (exchange.Outcome != FilerCallOutcome.Completed)
            {
                return new(exchange.Outcome, []);
            }

            // "{}" is not an empty list: that answers 404 above.
            if (!exchange.HasRecordList)
            {
                return new(FilerCallOutcome.Unknown, []);
            }

            foreach (var (record, _) in exchange.Records)
            {
                // A row we cannot read means the list is not whole.
                if (record.SubmissionId is null || record.RecordId is null)
                {
                    return new(FilerCallOutcome.Unknown, []);
                }

                found.Add(new FoundReturn(
                    record.SubmissionId, record.RecordId, record.PayeeRef,
                    TaxBanditsFilingStatus.Filing(record.FederalStatus?.Status)));
            }

            if (page >= exchange.TotalPages && exchange.Records.Count < PageSize)
            {
                return new(FilerCallOutcome.Completed, found);
            }
        }

        return new(FilerCallOutcome.Unknown, []);
    }

    public async Task<FilerReply<VendorConsent>> GetConsentAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        var exchange = await ExchangeAsync(
            "Consent", HttpMethod.Post, new Uri(hosts.Api, "OnlineAccess/Status"),
            new SubmissionRecordsRequest { SubmissionId = submissionId, RecordIds = RecordIds(returns) }, ct);

        return ReadReply<VendorConsent>(
            exchange,
            Keys(returns),
            record => record.RecordId,
            (id, record, failed) => failed
                ? Refused<VendorConsent>(id, record)
                : new(id, FilerReturnOutcome.Done, new VendorConsent(
                    TaxBanditsFilingStatus.Consent(record.ConsentStatus),
                    TaxBanditsFilingStatus.OnlineAccess(record.OnlineAccessStatus))));
    }

    public async Task<FilerReply<FilerDone>> OrderMailAsync(IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        var exchange = await ExchangeAsync(
            "Mail", HttpMethod.Post, new Uri(hosts.Api, "Utility/RequestPostalByRecordId"),
            new RecordIdsRequest { RecordIds = RecordIds(returns) }, ct);

        // Seen for a few minutes after a send: the whole request answers "not transmitted".
        return exchange.Outcome == FilerCallOutcome.Refused && exchange.Records.Count == 0
            && exchange.Errors.Any(error => IsNotTransmitted(error.Message))
                ? new(
                    FilerCallOutcome.Completed,
                    [.. returns.Select(item => new FilerReturnResult<FilerDone>(item.Id, FilerReturnOutcome.NotYetAllowed))])
                : ReadReply<FilerDone>(exchange, Keys(returns), record => record.RecordId, ReadMailed);
    }

    private static FilerReturnResult<FilerDone> ReadMailed(TaxReturnId id, WireRecord record, bool failed)
    {
        if (!failed)
        {
            return Done(id);
        }

        var isNotYetSent = IsNotTransmitted(record.Info)
            || (record.Errors?.Any(error => IsNotTransmitted(error.Message)) ?? false);

        return isNotYetSent
                ? new(id, FilerReturnOutcome.NotYetAllowed)
                : Refused<FilerDone>(id, record);
    }

    // The SSNs are decrypted here and nowhere else, one batch at a time, just before the send.
    // Null means the read failed and nothing may be sent; empty means every row was refused.
    [SuppressMessage("Design", "CA1031", Justification = "Any failure means nothing was sent; no request data may travel.")]
    private async Task<List<(NewReturn Return, string Digits)>?> ReadTinsAsync(
        IReadOnlyList<NewReturn> returns, List<FilerReturnResult<CreatedReturn>> refused, CancellationToken ct)
    {
        try
        {
            List<(NewReturn, string)> tins = [];

            foreach (var item in returns)
            {
                if (!string.Equals(item.Ssn.Hash.Value, item.Draft.SsnHash, StringComparison.Ordinal))
                {
                    logger.LogTaxBanditsSsnChanged(item.Id.ToString());
                    refused.Add(new(item.Id, FilerReturnOutcome.Refused, Error: new FilerError(SsnChangedError, "TIN")));

                    continue;
                }

                tins.Add((item, await encryptor.DecryptAsync(item.Ssn.Encrypted, ct)));
            }

            return tins;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogTaxBanditsCallFailed("Prepare", exception.GetType().Name);

            return null;
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "Any failure means nothing was sent; no request data may travel.")]
    private async Task<(FilerCallOutcome Outcome, FilerError? Error, List<(NewReturn, TinDetails)> Ready)> TokenizeAsync(
        List<(NewReturn Return, string Digits)> tins, List<FilerReturnResult<CreatedReturn>> refused, CancellationToken ct)
    {
        TokenizeRequest body;

        try
        {
            body = tokenizer.Encrypt(
                [.. tins.Select(tin => new TinToTokenize(tin.Return.Id.ToString(), TinType(tin.Digits), tin.Digits))]);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogTaxBanditsCallFailed("Tokenize", exception.GetType().Name);

            return (FilerCallOutcome.NotSent, null, []);
        }

        var exchange = await ExchangeAsync(
            "Tokenize", HttpMethod.Post, new Uri(hosts.FilingApi, "utility/tintokenization"), body, ct);

        if (exchange.Outcome != FilerCallOutcome.Completed
            && !(exchange.Outcome == FilerCallOutcome.Refused && exchange.Records.Count > 0))
        {
            return (exchange.Outcome, exchange.FirstError, []);
        }

        List<(NewReturn, TinDetails)> ready = [];

        foreach (var (item, digits) in tins)
        {
            var key = item.Id.ToString();
            var (record, failed) = exchange.Records.FirstOrDefault(entry => entry.Record.SequenceId == key);

            if (record is not null && !failed && !string.IsNullOrEmpty(record.TINToken))
            {
                ready.Add((item, new TinDetails
                {
                    Format = "TOKENIZED_TIN",
                    TINType = TinType(digits),
                    TIN = record.TINToken,
                }));
            }
            else
            {
                var error = TaxBanditsFilingStatus.Error(record?.Errors?.FirstOrDefault())
                    ?? new FilerError(NoTokenError, "TIN");
                refused.Add(new(item.Id, FilerReturnOutcome.Refused, Error: error));
            }
        }

        return (FilerCallOutcome.Completed, null, ready);
    }

    private CreateRequest BuildCreate(TaxForm form, int taxYear, List<(NewReturn Return, TinDetails Tin)> ready)
    {
        var settings = options.Value;

        return new CreateRequest
        {
            SubmissionManifest = new SubmissionManifest
            {
                TaxYear = taxYear.ToString(CultureInfo.InvariantCulture),
                // Each return carries its own, which TaxBandits honors.
                DistributionDetails = new DistributionDetails
                {
                    DistributionType = TaxBanditsFilingStatus.Distribution(DeliveryMethod.PostalAndOnline),
                },
            },
            ReturnHeader = new ReturnHeader
            {
                Business = new PayerBusiness
                {
                    BusinessId = settings.PayerBusinessId,
                    ContactDetails = new PayerContact
                    {
                        FirstNm = settings.PayerContactFirstName,
                        LastNm = settings.PayerContactLastName,
                        Phone = settings.PayerContactPhone,
                        Email = settings.PayerContactEmail,
                    },
                },
            },
            ReturnData = [.. ready.Select(item => BuildReturn(form, item.Return, item.Tin))],
        };
    }

    private static ReturnData BuildReturn(TaxForm form, NewReturn item, TinDetails tin)
    {
        var draft = item.Draft;
        var zip = draft.Address.PostalCode;

        return new ReturnData
        {
            SequenceId = item.Id.ToString(),
            ReturnManifest = new ReturnManifest
            {
                DistributionDetails = new DistributionDetails
                {
                    DistributionType = TaxBanditsFilingStatus.Distribution(item.Delivery),
                },
            },
            Recipient = new ReturnRecipient
            {
                TINDetails = tin,
                IndividualNm = new IndividualName
                {
                    FirstNm = draft.Name.FirstName,
                    LastNm = draft.Name.LastName,
                    Suffix = draft.Name.Suffix,
                },
                Address = new ReturnAddress
                {
                    Address1 = draft.Address.Street,
                    Address2 = draft.Address.Unit,
                    City = draft.Address.City,
                    ProvinceOrState = draft.Address.Region,
                    ZipCd = zip.Length == 9 ? $"{zip[..5]}-{zip[5..]}" : zip,
                },
                Email = draft.Email,
                // How a create whose reply was lost is found again.
                PayeeRef = item.BowlerId.ToString(),
            },
            // Box 3 for MISC, box 1 for NEC. For NEC the total is the pay: prizes and payouts are 0.
            MISCFormData = form == TaxForm.Misc1099 ? new MiscFormData { OtherIncome = draft.Amounts.Total } : null,
            NECFormData = form == TaxForm.Nec1099 ? new NecFormData { NEC = draft.Amounts.Pay } : null,
        };
    }

    // Not yet proven in the sandbox. Lowercase, as the path the sandbox accepted for the MISC.
    private static string CreatePath(TaxForm form)
    {
        if (form == TaxForm.Misc1099)
        {
            return "form1099misc/create";
        }

        return form == TaxForm.Nec1099
            ? "form1099nec/create"
            : throw new ArgumentOutOfRangeException(nameof(form), form.Name, "No TaxBandits create path.");
    }

    // FORM1099NEC is not yet proven in the sandbox.
    private static string FormTypeOf(TaxForm form)
    {
        if (form == TaxForm.Misc1099)
        {
            return "FORM1099MISC";
        }

        return form == TaxForm.Nec1099
            ? "FORM1099NEC"
            : throw new ArgumentOutOfRangeException(nameof(form), form.Name, "No TaxBandits form type.");
    }

    [SuppressMessage("Design", "CA1031", Justification = "Every failure becomes our own outcome; no vendor text or request data may travel.")]
    private async Task<Exchange> ExchangeAsync(
        string operation, HttpMethod method, Uri uri, object? body, CancellationToken ct)
    {
        string token;

        try
        {
            var result = await tokens.GetAsync(ct);

            if (result.IsError)
            {
                return new(FilerCallOutcome.NotSent);
            }

            token = result.Value;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogTaxBanditsCallFailed("Token", exception.GetType().Name);

            return new(FilerCallOutcome.NotSent);
        }

        try
        {
            using var request = new HttpRequestMessage(method, uri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.TryAddWithoutValidation("Referer", options.Value.ReferenceId);

            if (body is not null)
            {
                request.Content = JsonContent.Create(body, options: TaxBanditsFilingJson.Options);
            }

            using var response = await clients.CreateClient(TaxBanditsConfiguration.FilingClient).SendAsync(request, ct);

            return await ReadAsync(operation, response, ct);
        }
        catch (HttpRequestException exception) when (exception.HttpRequestError
            is HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError or HttpRequestError.SecureConnectionError)
        {
            logger.LogTaxBanditsCallFailed(operation, exception.HttpRequestError.ToString());

            return new(FilerCallOutcome.NotSent);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // The type name only: a JSON error can quote the body.
            logger.LogTaxBanditsCallFailed(operation, exception.GetType().Name);

            return new(FilerCallOutcome.Unknown);
        }
    }

    private async Task<Exchange> ReadAsync(string operation, HttpResponseMessage response, CancellationToken ct)
    {
        var status = (int)response.StatusCode;

        switch (status)
        {
            case StatusCodes.Status401Unauthorized:
                tokens.Drop();
                logger.LogTaxBanditsError(operation, status, null);
                return new(FilerCallOutcome.NotSent);
            case StatusCodes.Status402PaymentRequired:
                logger.LogTaxBanditsError(operation, status, null);
                return new(FilerCallOutcome.NoCredit);
            case StatusCodes.Status429TooManyRequests:
                logger.LogTaxBanditsError(operation, status, null);
                return new(FilerCallOutcome.RateLimited);
            case StatusCodes.Status408RequestTimeout or >= StatusCodes.Status500InternalServerError
                or >= StatusCodes.Status300MultipleChoices and < StatusCodes.Status400BadRequest:
                logger.LogTaxBanditsError(operation, status, null);
                return new(FilerCallOutcome.Unknown);
            default:
                break;
        }

        WireReply? reply = null;
        IReadOnlyList<(WireRecord Record, bool Failed)> records = [];
        var unreadable = false;

        try
        {
            reply = await response.Content.ReadFromJsonAsync<WireReply>(TaxBanditsFilingJson.Options, ct);
            records = reply?.ReadRecords() ?? [];
        }
        catch (JsonException)
        {
            unreadable = true;

            // Not the exception: its message can quote the body.
            logger.LogTaxBanditsCallFailed(operation, nameof(JsonException));
        }

        var errors = reply?.Errors ?? [];

        foreach (var code in errors.Concat(records.SelectMany(entry => entry.Record.Errors ?? []))
            .Select(error => TaxBanditsFilingStatus.Code(error.Id))
            .Distinct())
        {
            logger.LogTaxBanditsError(operation, status, code);
        }

        if (errors.Any(error => error.Id == ExpiredTokenError))
        {
            tokens.Drop();

            return new(FilerCallOutcome.NotSent);
        }

        if (errors.Any(error => error.Id == NoCreditError))
        {
            return new(FilerCallOutcome.NoCredit);
        }

        if (!response.IsSuccessStatusCode)
        {
            if (errors.Length == 0)
            {
                logger.LogTaxBanditsError(operation, status, null);
            }

            return new(FilerCallOutcome.Refused)
            {
                SubmissionId = reply?.SubmissionId,
                Records = records,
                Errors = errors,
            };
        }

        // A 2xx we cannot read in full is no answer: an empty record list would pass for "none".
        return reply is null || unreadable
            ? new(FilerCallOutcome.Unknown)
            : new(FilerCallOutcome.Completed)
            {
                SubmissionId = reply.SubmissionId,
                Records = records,
                Errors = errors,
                TotalPages = reply.TotalPages,
                HasRecordList = reply.HasRecordList,
            };
    }

    // A refusal that names our returns (all failed, status 400) is an answer about each of them.
    private static FilerReply<T> ReadReply<T>(
        Exchange exchange,
        IReadOnlyList<(TaxReturnId Id, string Key)> requested,
        Func<WireRecord, string?> keyOf,
        Func<TaxReturnId, WireRecord, bool, FilerReturnResult<T>> read)
        where T : class
    {
        if (exchange.Outcome is not (FilerCallOutcome.Completed or FilerCallOutcome.Refused))
        {
            return new(exchange.Outcome, []);
        }

        List<FilerReturnResult<T>> results = [];

        foreach (var (id, key) in requested)
        {
            var (record, failed) = exchange.Records.FirstOrDefault(entry => keyOf(entry.Record) == key);

            if (record is not null)
            {
                results.Add(read(id, record, failed));
            }
        }

        return results.Count == 0 && exchange.Outcome == FilerCallOutcome.Refused
            ? new(FilerCallOutcome.Refused, [], exchange.FirstError)
            : new(FilerCallOutcome.Completed, results);
    }

    private static bool IsGone(Exchange exchange, int asked)
        => exchange.Outcome == FilerCallOutcome.Refused
            && exchange.Records.Count == 0
            && (exchange.Has(EmptySubmissionError) || (asked == 1 && exchange.Has(DeletedRecordError)));

    private static VendorReturnStatus ReadStatus(WireRecord record)
    {
        var filing = TaxBanditsFilingStatus.Filing(record.FederalStatus?.Status);

        return new(
            filing,
            TaxBanditsFilingStatus.OnlineAccess(record.Distribution?.OnlineAccessStatus?.Status),
            TaxBanditsFilingStatus.Mailing(record.Distribution?.PostalStatus?.Status),
            filing == VendorFilingStatus.Rejected
                ? TaxBanditsFilingStatus.Error(record.FederalStatus?.Errors?.FirstOrDefault())
                : null);
    }

    private static FilerReturnResult<CreatedReturn> Created(TaxReturnId id, string? submissionId, string? recordId)
        => submissionId is not null && recordId is not null
            ? new(id, FilerReturnOutcome.Done, new CreatedReturn(submissionId, recordId))
            : new(id, FilerReturnOutcome.Unknown);

    private static FilerReturnResult<FilerDone> Done(TaxReturnId id)
        => new(id, FilerReturnOutcome.Done, new FilerDone());

    private static FilerReturnResult<VendorReturnStatus> Gone(TaxReturnId id)
        => new(id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Deleted));

    private static FilerReturnResult<T> Refused<T>(TaxReturnId id, WireRecord record)
        where T : class
        => new(id, FilerReturnOutcome.Refused, Error: TaxBanditsFilingStatus.Error(record.Errors?.FirstOrDefault()));

    private static bool HasError(WireRecord record, string code)
        => record.Errors?.Any(error => error.Id == code) ?? false;

    private static bool IsNotTransmitted(string? text)
        => text?.Contains(NotTransmittedText, StringComparison.OrdinalIgnoreCase) ?? false;

    private static string TinType(string digits) => digits[0] == '9' ? "ITIN" : "SSN";

    private static IReadOnlyList<string> RecordIds(IReadOnlyList<VendorReturn> returns)
        => [.. returns.Select(item => item.RecordId)];

    private static IReadOnlyList<(TaxReturnId Id, string Key)> Keys(IReadOnlyList<VendorReturn> returns)
        => [.. returns.Select(item => (item.Id, item.RecordId))];

    private Uri SubmissionUri(string path, string submissionId, IReadOnlyList<VendorReturn> returns)
        => new(
            hosts.FilingApi,
            $"{path}?submissionId={Uri.EscapeDataString(submissionId)}"
            + $"&recordIds={string.Join(',', returns.Select(item => Uri.EscapeDataString(item.RecordId)))}");

    // A class, not a record: a record would print the reply's records.
    private sealed class Exchange(FilerCallOutcome outcome)
    {
        public FilerCallOutcome Outcome { get; } = outcome;

        public string? SubmissionId { get; init; }

        public IReadOnlyList<(WireRecord Record, bool Failed)> Records { get; init; } = [];

        public WireError[] Errors { get; init; } = [];

        public int TotalPages { get; init; }

        public bool HasRecordList { get; init; }

        public FilerError? FirstError => TaxBanditsFilingStatus.Error(Errors.Length > 0 ? Errors[0] : null);

        public bool Has(string code) => Errors.Any(error => error.Id == code);
    }
}