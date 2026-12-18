using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.TaxBandits;

/// <summary>
/// The only test that calls TaxBandits. Run by hand, against the sandbox, with the keys in the API's user secrets and
/// made-up names and numbers. It saves each reply under TaxBandits/Replies, keys and token replaced, for the adapter
/// tests to replay.
/// </summary>
[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxBanditsSandboxCheckoutTests
{
    private static readonly string[] KeyNames = ["ClientId", "ClientSecret", "UserToken", "ReferenceId"];

    [Fact(DisplayName = "Sandbox should accept a token, fail a TIN ending 000 and match another", Explicit = true)]
    public async Task Sandbox_ShouldAnswer()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var output = TestContext.Current.TestOutputHelper!;
        var recorder = new ReplyRecorder(output);
        await using var app = BuildApp(recorder);
        await using var scope = app.Services.CreateAsyncScope();
        var matcher = scope.ServiceProvider.GetRequiredService<ITinMatcher>();
        var encryptor = scope.ServiceProvider.GetRequiredService<IEncryptor<BowlerPii>>();
        // Made-up numbers, new each run: TaxBandits locks a number for 96 hours after three tries. It refuses
        // 123456789, repeated digits and the never-issued ranges.
        var stem = $"1234{RandomNumberGenerator.GetInt32(0, 10)}{RandomNumberGenerator.GetInt32(1, 10)}";
        var failTin = await encryptor.EncryptAsync($"{stem}000", ct);
        var matchTin = await encryptor.EncryptAsync($"{stem}780", ct);
        var name = NameFactory.Create("Testy", "Van Sample");
        var corrected = NameFactory.Create("Testy", "Sample");
        var failId = Guid.NewGuid();
        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

        // Act
        var token = await app.Services.GetRequiredService<TaxBanditsTokenProvider>().RequestNewAsync(ct);

        recorder.Label = "submit-fail";
        var fail = await matcher.SubmitAsync(failId, name, failTin, ct);
        recorder.Label = "submit-match";
        var match = await matcher.SubmitAsync(Guid.NewGuid(), name, matchTin, ct);
        recorder.Label = "list";
        var found = await matcher.FindAsync(failId, yesterday, tomorrow, ct);
        recorder.Label = "status-fail";
        var failed = await PollAsync(matcher, fail, ct);
        recorder.Label = "status-match";
        var matched = await PollAsync(matcher, match, ct);

        // Does a repeat of the pair use a try, and does a corrected name start over? Each result is awaited, since
        // only a failed check uses a try.
        recorder.Label = "submit-repeat";
        var repeat = await matcher.SubmitAsync(Guid.NewGuid(), name, failTin, ct);
        recorder.Label = "submit-corrected-name";
        var correctedName = await matcher.SubmitAsync(Guid.NewGuid(), corrected, failTin, ct);
        recorder.Label = "status-corrected-name";
        var correctedAnswer = await PollAsync(matcher, correctedName, ct);
        recorder.Label = "submit-last-try";
        var lastTry = await matcher.SubmitAsync(Guid.NewGuid(), NameFactory.Create("Testy", "Sampler"), failTin, ct);
        recorder.Label = "status-last-try";
        var lastAnswer = await PollAsync(matcher, lastTry, ct);
        recorder.Label = "submit-no-tries";
        var noTries = await matcher.SubmitAsync(Guid.NewGuid(), NameFactory.Create("Testy", "Samples"), failTin, ct);

        recorder.Label = "status-unknown";
        var unknown = await matcher.GetStatusAsync(Guid.NewGuid().ToString(), Guid.NewGuid().ToString(), ct);

        output.WriteLine($"fail: {fail}\nmatch: {match}\nfound: {found}\nfailed: {failed}\nmatched: {matched}");
        output.WriteLine($"repeat: {repeat}\ncorrected name: {correctedName}\nlast try: {lastTry}\nno tries: {noTries}\nunknown: {unknown}");

        // Assert
        token.IsError.ShouldBeFalse();
        fail.Outcome.ShouldBe(TinSubmitOutcome.Accepted);
        match.Outcome.ShouldBe(TinSubmitOutcome.Accepted);
        found.Outcome.ShouldBe(TinLookupOutcome.Found);
        failed.ShouldBe(TinAnswer.NotMatched);
        matched.ShouldBe(TinAnswer.Matched);
        correctedAnswer.ShouldBe(TinAnswer.NotMatched);
        lastAnswer.ShouldBe(TinAnswer.NotMatched);
        noTries.Outcome.ShouldBe(TinSubmitOutcome.Rejected);
    }

    [Fact(DisplayName = "Sandbox should show what a wrong reference id gets back", Explicit = true)]
    public async Task Sandbox_ShouldRefuseAWrongReferenceId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var output = TestContext.Current.TestOutputHelper!;
        var recorder = new ReplyRecorder(output) { Label = "wrong-reference" };
        await using var app = BuildApp(recorder, referenceId: "not-our-reference-id");
        await using var scope = app.Services.CreateAsyncScope();
        var matcher = scope.ServiceProvider.GetRequiredService<ITinMatcher>();
        var encryptor = scope.ServiceProvider.GetRequiredService<IEncryptor<BowlerPii>>();
        var tin = await encryptor.EncryptAsync("123456780", ct);

        // Act
        var result = await matcher.SubmitAsync(Guid.NewGuid(), NameFactory.Create("Testy", "Sample"), tin, ct);

        output.WriteLine($"wrong reference: {result}");

        // Assert
        result.Outcome.ShouldNotBe(TinSubmitOutcome.Accepted);
    }

    [Fact(DisplayName = "Sandbox should take an NEC through draft, delete, transmit, consent and mail", Explicit = true)]
    public async Task Sandbox_ShouldFileAnNec()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var output = TestContext.Current.TestOutputHelper!;
        var recorder = new ReplyRecorder(output);
        await using var app = BuildApp(recorder);
        await using var scope = app.Services.CreateAsyncScope();
        var filer = scope.ServiceProvider.GetRequiredService<IInformationReturnFiler>();
        var encryptor = scope.ServiceProvider.GetRequiredService<IEncryptor<BowlerPii>>();
        var hasher = scope.ServiceProvider.GetRequiredService<IHasher<BowlerPii>>();

        async Task<NewReturn> MadeUpAsync(string lastName, string digits, string? email, DeliveryMethod delivery)
        {
            var hash = hasher.Hash(digits);

            return new NewReturn
            {
                Id = TaxReturnId.New(),
                BowlerId = BowlerId.New(),
                Draft = new TaxReturnDraftInput(
                    RecipientName.Create("Testy", lastName, null).Value,
                    RecipientAddress.Create(AddressFactory.CreateUsAddress()).Value,
                    email,
                    ReturnAmounts.Create(YearlyEarningsTotalFactory.Create(0m, 0m, 2500m)).Value,
                    hash.Value),
                Delivery = delivery,
                Ssn = new TinSsn(await encryptor.EncryptAsync(digits, ct), hash),
            };
        }

        static string Show<T>(FilerReply<T> reply)
            where T : class
            => $"{reply.Outcome} {reply.Error} | {string.Join("; ", reply.Returns)}";

        // New numbers each run, so TaxBandits' duplicate check never sees an earlier run.
        var stem = $"1234{RandomNumberGenerator.GetInt32(0, 10)}{RandomNumberGenerator.GetInt32(1, 10)}";
        var sentSsn = $"{stem}421";
        // Email only is what the app sends before January 25, and it leaves a mail order to make.
        var sent = await MadeUpAsync("Necsent", sentSsn, "nec.sandbox@example.com", DeliveryMethod.OnlineAccess);
        // Online delivery with no email is refused, so one create shows both a success and an NEC error record.
        var noEmail = await MadeUpAsync("Necnoemail", $"{stem}532", email: null, DeliveryMethod.PostalAndOnline);
        var deleted = await MadeUpAsync("Necdeleted", $"{stem}643", "nec.delete@example.com", DeliveryMethod.OnlineAccess);
        var misc1099 = await MadeUpAsync("Miscsent", $"{stem}754", "misc.sandbox@example.com", DeliveryMethod.OnlineAccess);

        // Act
        recorder.Label = "nec-create-partial";
        var created = await filer.CreateAsync(new CreateReturnsRequest(TaxForm.Nec1099, 2026, [sent, noEmail]), ct);
        output.WriteLine($"create partial: {Show(created)}");
        var first = created.For(sent.Id).Value.ShouldNotBeNull();
        VendorReturn[] firstReturns = [new(sent.Id, first.RecordId)];

        recorder.Label = "nec-list";
        var list = await filer.ListAsync(TaxForm.Nec1099, 2026, ct);
        output.WriteLine($"list: {list.Outcome} count {list.Returns.Count} "
            + string.Join("; ", list.Returns.Where(found => found.RecordId == first.RecordId)));

        recorder.Label = "nec-duplicate-misc";
        var misc = await filer.CreateAsync(new CreateReturnsRequest(TaxForm.Misc1099, 2026, [sent]), ct);
        output.WriteLine($"MISC, same person and amount as the NEC draft: {Show(misc)}");

        recorder.Label = "nec-duplicate-nec";
        var again = await filer.CreateAsync(new CreateReturnsRequest(TaxForm.Nec1099, 2026, [sent]), ct);
        output.WriteLine($"second NEC, same person and amount: {Show(again)}");

        if (misc.For(sent.Id).Value is { } miscDraft)
        {
            recorder.Label = "nec-duplicate-misc-delete";
            var removed = await filer.DeleteAsync(
                TaxForm.Misc1099, 2026, miscDraft.SubmissionId, [new(sent.Id, miscDraft.RecordId)], ct);
            output.WriteLine($"delete the MISC copy: {Show(removed)}");
        }

        recorder.Label = "nec-create-to-delete";
        var toDelete = await filer.CreateAsync(new CreateReturnsRequest(TaxForm.Nec1099, 2026, [deleted]), ct);
        var draft = toDelete.For(deleted.Id).Value.ShouldNotBeNull();
        VendorReturn[] draftReturns = [new(deleted.Id, draft.RecordId)];

        recorder.Label = "nec-status-draft";
        output.WriteLine($"status of draft: {Show(await filer.GetStatusAsync(draft.SubmissionId, draftReturns, ct))}");
        recorder.Label = "nec-delete";
        var delete = await filer.DeleteAsync(TaxForm.Nec1099, 2026, draft.SubmissionId, draftReturns, ct);
        output.WriteLine($"delete: {Show(delete)}");
        recorder.Label = "nec-status-deleted";
        output.WriteLine($"status of deleted: {Show(await filer.GetStatusAsync(draft.SubmissionId, draftReturns, ct))}");

        recorder.Label = "nec-transmit";
        var transmit = await filer.TransmitAsync(first.SubmissionId, firstReturns, ct);
        output.WriteLine($"transmit: {Show(transmit)}");
        recorder.Label = "nec-status-transmitted";
        output.WriteLine($"status sent: {Show(await filer.GetStatusAsync(first.SubmissionId, firstReturns, ct))}");
        recorder.Label = "misc-create";
        var miscCreated = await filer.CreateAsync(new CreateReturnsRequest(TaxForm.Misc1099, 2026, [misc1099]), ct);
        var miscSent = miscCreated.For(misc1099.Id).Value.ShouldNotBeNull();
        VendorReturn[] miscReturns = [new(misc1099.Id, miscSent.RecordId)];
        recorder.Label = "misc-transmit";
        output.WriteLine($"transmit MISC: {Show(await filer.TransmitAsync(miscSent.SubmissionId, miscReturns, ct))}");
        recorder.Label = "misc-consent";
        output.WriteLine($"consent MISC, at once: {Show(await filer.GetConsentAsync(miscSent.SubmissionId, miscReturns, ct))}");
        recorder.Label = "nec-consent";
        var consent = await filer.GetConsentAsync(first.SubmissionId, firstReturns, ct);
        output.WriteLine($"consent: {Show(consent)}");

        // A mail order is refused for some minutes after transmit.
        recorder.Label = "nec-mail";
        var mail = await filer.OrderMailAsync(firstReturns, ct);
        output.WriteLine($"mail: {Show(mail)}");

        for (var i = 0; i < 20 && mail.For(sent.Id).Outcome == FilerReturnOutcome.NotYetAllowed; i++)
        {
            await Task.Delay(TimeSpan.FromMinutes(1), ct);
            recorder.Label = "nec-mail-retry";
            mail = await filer.OrderMailAsync(firstReturns, ct);
            output.WriteLine($"mail, after {i + 1} min: {Show(mail)}");
        }

        recorder.Label = "nec-consent-later";
        consent = await filer.GetConsentAsync(first.SubmissionId, firstReturns, ct);
        output.WriteLine($"consent later: {Show(consent)}");
        recorder.Label = "misc-consent-later";
        output.WriteLine($"consent MISC later: {Show(await filer.GetConsentAsync(miscSent.SubmissionId, miscReturns, ct))}");

        recorder.Label = "nec-status-after-mail";
        output.WriteLine($"status after mail: {Show(await filer.GetStatusAsync(first.SubmissionId, firstReturns, ct))}");
        output.WriteLine($"sent SSN ends {sentSsn[^4..]}");

        // Assert
        created.For(noEmail.Id).Outcome.ShouldBe(FilerReturnOutcome.Refused);
        list.Returns.ShouldContain(found => found.RecordId == first.RecordId);
        delete.For(deleted.Id).Outcome.ShouldBe(FilerReturnOutcome.Done);
        transmit.For(sent.Id).Outcome.ShouldBe(FilerReturnOutcome.Done);
        consent.For(sent.Id).Outcome.ShouldBe(FilerReturnOutcome.Done);
        mail.For(sent.Id).Outcome.ShouldBe(FilerReturnOutcome.Done);
    }

    private static WebApplication BuildApp(ReplyRecorder recorder, string? referenceId = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.Configuration.AddUserSecrets(typeof(AppDbContext).Assembly);

        // Set here, after the secrets, so this test can never reach the live host.
        builder.Configuration["TaxBandits:Environment"] = "Sandbox";

        if (referenceId is not null)
        {
            builder.Configuration["TaxBandits:ReferenceId"] = referenceId;
        }

        recorder.Secrets =
        [
            .. KeyNames
                .Select(key => builder.Configuration[$"TaxBandits:{key}"])
                .Where(value => !string.IsNullOrEmpty(value))
                .Select(value => value!)
        ];

        builder.AddTaxBandits();
        builder.Services.AddSingleton(TimeProvider.System).AddTestBowlerPii();

        string[] clients =
        [
            TaxBanditsConfiguration.TokenClient,
            TaxBanditsConfiguration.ApiClient,
            TaxBanditsConfiguration.FilingClient,
        ];

        foreach (var client in clients)
        {
            builder.Services.AddHttpClient(client).AddHttpMessageHandler(() => new RecordingHandler(recorder));
        }

        return builder.Build();
    }

    private static async Task<TinAnswer> PollAsync(ITinMatcher matcher, TinSubmitResult sent, CancellationToken ct)
    {
        var answer = sent.Answer;

        for (var i = 0; i < 20 && answer == TinAnswer.Pending && sent.RecordId is not null; i++)
        {
            await Task.Delay(TimeSpan.FromSeconds(15), ct);
            answer = (await matcher.GetStatusAsync(sent.SubmissionId!, sent.RecordId, ct)).Answer;
        }

        return answer;
    }

    // Saves replies only, and only ever of made-up data.
    private sealed class ReplyRecorder(ITestOutputHelper output)
    {
        public const string DefaultLabel = "reply";

        private const string Redacted = "made-up";

        public string Label { get; set; } = DefaultLabel;

        public IReadOnlyList<string> Secrets { get; set; } = [];

        public async Task SaveAsync(HttpRequestMessage request, HttpResponseMessage response, CancellationToken ct)
        {
            await response.Content.LoadIntoBufferAsync(ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            var isToken = request.RequestUri!.AbsolutePath.EndsWith("tbsauth", StringComparison.Ordinal);

            if (JsonNode.Parse(body) is JsonObject reply)
            {
                if (isToken && reply["AccessToken"] is not null)
                {
                    reply["AccessToken"] = "access-token-made-up";
                }

                HideBusiness(reply, insideBusiness: false);
                body = reply.ToJsonString();
            }

            body = Secrets.Aggregate(body, (text, secret) => text.Replace(secret, Redacted, StringComparison.Ordinal));

            var label = Label;

            if (isToken)
            {
                label = Label == DefaultLabel ? "token" : $"{Label}-token";
            }
            else if (request.RequestUri.AbsolutePath.EndsWith("Business/List", StringComparison.Ordinal))
            {
                label = "business-list";
            }

            var name = $"{label}-{(int)response.StatusCode}.json";

            output.WriteLine($"{name}: {body}");
            await File.WriteAllTextAsync(Path.Combine(RepliesFolder(), name), body, ct);
        }

        // The sandbox account's own business: its ids, name, EIN and address stay out of the repo.
        private static void HideBusiness(JsonNode? node, bool insideBusiness)
        {
            if (node is JsonArray array)
            {
                foreach (var item in array)
                {
                    HideBusiness(item, insideBusiness);
                }

                return;
            }

            if (node is not JsonObject values)
            {
                return;
            }

            foreach (var (key, value) in values.ToList())
            {
                if (key == "BusinessId" && value is not null)
                {
                    values[key] = "00000000-0000-0000-0000-00000000b001";
                }
                else if (value is JsonValue text && insideBusiness && text.GetValueKind() == JsonValueKind.String)
                {
                    values[key] = Redacted;
                }
                else
                {
                    HideBusiness(value, insideBusiness || key.StartsWith("Business", StringComparison.Ordinal));
                }
            }
        }

        private static string RepliesFolder()
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);

            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Neba.Api.Tests.csproj")))
            {
                folder = folder.Parent;
            }

            var replies = Path.Combine(folder!.FullName, "TaxBandits", "Replies");
            Directory.CreateDirectory(replies);

            return replies;
        }
    }

    private sealed class RecordingHandler(ReplyRecorder recorder)
        : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);
            await recorder.SaveAsync(request, response, cancellationToken);

            return response;
        }
    }
}