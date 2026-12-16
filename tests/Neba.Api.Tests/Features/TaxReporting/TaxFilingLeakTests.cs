using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Moq;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.Api.Tests.Encryption;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.Api.Tests.TaxBandits;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxFilingLeakTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string Ssn = "523456789";
    private const string First = "Zebulon";
    private const string Last = "Quillfeather";
    private const decimal Prize = 4_321.09m;

    private readonly List<DiscordAlert> _alerts = [];
    private readonly FakeLogCollector _logs = new();
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly RecordingTaxFilingAuditLog _audit = new();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private FakeLogger<T> Logger<T>() => new(_logs);

    [Theory(DisplayName = "Preparing and filing should put no SSN, name or amount in a log, alert, job or stored error")]
    [InlineData(false, TestDisplayName = "Every call succeeds")]
    [InlineData(true, TestDisplayName = "The vendor echoes the request in its errors")]
    public async Task PrepareAndFile_ShouldLeakNothing(bool refuses)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        string ciphertext = null!;
        await TaxFilingSeed.BowlersAsync(fixture, [(First, Last, Ssn, Prize)], ct, async digits =>
            ciphertext = (await TestBowlerPii.CreateEncryptor().EncryptAsync(digits, ct)).Value);

        using var server = new TaxBanditsServer();
        server.Token().CreateSucceeds();
        var echo = $$"""{"Errors":[{"Id":"F00-000001","Name":"{{Ssn}}","Message":"{{First}} {{Last}} {{Ssn}} 523-45-6789"}]}""";
        server.Transmit(refuses ? 400 : 200, refuses ? echo : "{}");
        await using var harness = new TaxBanditsHarness(server);

        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback((DiscordAlert alert, CancellationToken _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);
        var actors = new FilingActorReader(new StubStoredSessionReader
        {
            Record = StoredRefreshTokenFactory.Create(twoFactorCodeAcceptedAt: TaxFilingSeed.Now),
        });
        var clock = TaxFilingSeed.Clock();
        var caller = new FilingCaller(Ulid.NewUlid(), "staff@example.com");

        TaxFilingAlerts Alerts(AppDbContext db)
            => new(db, TinTestLocks.Granting().Object, notifier.Object, clock, Logger<TaxFilingAlerts>());

        // Act
        await using (var db = fixture.CreateDbContext())
        {
            await new PrepareTaxReturnsCommandHandler(
                    db, TaxFilingSeed.Lock(), actors, TaxFilingSeed.Reader(db, harness.Filer),
                    new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)), new VendorDraftChecker(harness.Filer),
                    harness.Filer, _audit, _scheduler, clock)
                .HandleAsync(new PrepareTaxReturnsCommand
                {
                    Form = TaxForm.Misc1099,
                    TaxYear = TaxFilingSeed.Year,
                    OverrideReasons = new Dictionary<BowlerId, string>(),
                    Caller = caller,
                }, ct);
        }

        await using (var db = fixture.CreateDbContext())
        {
            await new PrepareTaxReturnsJobHandler(
                    db, TaxFilingSeed.Lock(), new TinSsnReader(db), harness.Filer, Alerts(db), _scheduler, clock)
                .ExecuteAsync(_scheduler.Enqueued.OfType<PrepareTaxReturnsJob>().Single(), ct);
        }

        await using (var db = fixture.CreateDbContext())
        {
            await new FileTaxReturnsCommandHandler(
                    db, TaxFilingSeed.Lock(), actors, TaxFilingSeed.Reader(db, harness.Filer),
                    new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)), _audit, _scheduler, clock)
                .HandleAsync(new FileTaxReturnsCommand(TaxForm.Misc1099, TaxFilingSeed.Year, 1, caller), ct);
        }

        await using (var db = fixture.CreateDbContext())
        {
            await new FileTaxReturnsJobHandler(
                    db, TaxFilingSeed.Lock(), TaxFilingSeed.Reader(db, harness.Filer),
                    new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)), harness.Filer, Alerts(db), _scheduler, clock)
                .ExecuteAsync(_scheduler.Enqueued.OfType<FileTaxReturnsJob>().Single(), ct);
        }

        // Assert
        server.RequestsTo("/create").ShouldHaveSingleItem(); // the sweep ran the real path
        server.RequestsTo("/transmit").ShouldHaveSingleItem();
        var secrets = SsnLeakAssertions.SecretsFor(Ssn, ciphertext);
        string[] personal = [First, Last, "4321.09", "4,321.09"];
        var logs = _logs.GetSnapshot().Concat(harness.Logs.GetSnapshot()).ToList();
        var logText = string.Join('\n', logs.Select(record =>
            $"{record.Message} {record.Exception} {JsonSerializer.Serialize(record.StructuredState)}"));
        var alertText = JsonSerializer.Serialize(_alerts.Select(a => new { a.Title, a.Body, a.Metadata }));
        var jobText = JsonSerializer.Serialize(_scheduler.Enqueued.Cast<object>().ToList());

        SsnLeakAssertions.ShouldHoldNone(logs, secrets);
        _alerts.ShouldNotBeEmpty();
        _alerts.ForEach(alert => SsnLeakAssertions.ShouldHoldNone(alert, secrets));
        SsnLeakAssertions.ShouldHoldNone(jobText, secrets);
        SsnLeakAssertions.ShouldHoldNone(await StoredErrorsAsync(ct), secrets);
        foreach (var value in personal)
        {
            logText.ShouldNotContain(value);
            alertText.ShouldNotContain(value);
            jobText.ShouldNotContain(value);
        }
    }

    [Fact(DisplayName = "The financial tables should hold no SSN and no SSN ciphertext")]
    public async Task FinancialTables_ShouldHoldNoSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.BowlersAsync(fixture, [(First, Last, Ssn, Prize)], ct);
        await TaxFilingSeed.DraftsAsync(fixture, bowlers, ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var rows = await db.Database.SqlQueryRaw<string>(
            """
            SELECT to_jsonb(r)::text AS "Value" FROM financial.tax_returns r
            UNION ALL SELECT to_jsonb(f)::text FROM financial.tax_filings f
            """).ToListAsync(ct);

        // Assert (the SSN hash is stored by design)
        var text = string.Join('\n', rows);
        text.ShouldNotBeEmpty();
        text.ShouldNotContain(Ssn);
        text.ShouldNotContain("523-45-6789");
        text.ShouldNotContain(BowlerSsnCiphertext);
    }

    private const string BowlerSsnCiphertext = "test-ciphertext-not-decryptable";

    private async Task<string> StoredErrorsAsync(CancellationToken ct)
        => string.Join(' ', (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Select(r => $"{r.ErrorCode} {r.ErrorField}"));
}
