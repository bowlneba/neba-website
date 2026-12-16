using System.Diagnostics.CodeAnalysis;

using Hangfire.Common;
using Hangfire.Storage;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Tests.Encryption;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Legacy.Bowlers;

[UnitTest]
[Component("Legacy")]
public sealed class BowlerSsnSyncJobSerializationTests
{
    [Fact(DisplayName = "BowlerSsnSyncJob should round-trip through Hangfire's invocation data with only the int argument")]
    public void BowlerSsnSyncJob_ShouldRoundTripThroughHangfire()
    {
        // Arrange
        var job = Job.FromExpression<BowlerSsnSyncJob>(j => j.SyncAsync(100_001, CancellationToken.None));

        // Act
        var data = InvocationData.SerializeJob(job);
        var back = data.DeserializeJob();

        // Assert
        back.Type.ShouldBe(typeof(BowlerSsnSyncJob));
        back.Method.Name.ShouldBe(nameof(BowlerSsnSyncJob.SyncAsync));
        back.Args[0].ShouldBe(100_001);
        data.Arguments.ShouldNotContain("Ssn", Case.Insensitive);
    }
}

[IntegrationTest]
[Component("Legacy")]
[Collection(nameof(LegacyDatabasesTestScope))]
public sealed class BowlerSsnSyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private const int LegacyId = 100_001;
    private const string Digits = "923456789";

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly FakeLogger<BowlerSsnSyncJob> _logger = new();
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly List<DiscordAlert> _alerts = [];

    // Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;

    private SqlConnection _legacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(
            nameof(BowlerSsnSyncJobTests), LegacySoftwareBowlersTable.CreateAsync);
        await _legacyDatabase.ResetAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private BowlerSsnSyncJob CreateJob(IEncryptor<BowlerPii>? encryptor = null)
        => new(
            _legacyConnection,
            new LegacyBowlerSsnImport(
                _dbContext,
                new BowlerSsnStore(_dbContext, new RecordingBowlerSsnAuditLog()),
                LegacySsnSamples.CreateDecryptor(),
                TestBowlerPii.CreateHasher(),
                encryptor ?? TestBowlerPii.CreateEncryptor(),
                new FakeLogger<LegacyBowlerSsnImport>(),
                TinTestServices.Profiles(_dbContext),
                TimeProvider.System),
            _notifier.Object,
            _logger,
            TinTestServices.Alerts(_dbContext, _notifier.Object));

    private async Task<BowlerId> SeedBowlerAsync()
    {
        var bowler = BowlerFactory.Create(legacyId: LegacyId);
        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler.Id;
    }

    private async Task<BowlerSsn?> ReadSsnAsync(BowlerId id)
    {
        await using var db = fixture.CreateDbContext();

        return await db.Set<BowlerSsn>().AsNoTracking()
            .SingleOrDefaultAsync(s => s.BowlerId == id, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "SyncAsync should read the Software SSN and save it for the matching website bowler")]
    public async Task SyncAsync_ShouldSaveSsn()
    {
        // Arrange
        await LegacySoftwareBowlersTable.InsertAsync(_legacyConnection, LegacyId, ssn: LegacySsnSamples.Encrypt(Digits));
        var bowlerId = await SeedBowlerAsync();

        // Act
        await CreateJob().SyncAsync(LegacyId, TestContext.Current.CancellationToken);

        // Assert
        (await ReadSsnAsync(bowlerId)).ShouldNotBeNull().Ssn.Hash.ShouldBe(TestBowlerPii.Hash(Digits).Value);
    }

    [Fact(DisplayName = "SyncAsync should alert that the Software's SSN differs from one the website owns")]
    public async Task SyncAsync_ShouldSendOwedDifferenceAlert()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await LegacySoftwareBowlersTable.InsertAsync(_legacyConnection, LegacyId, ssn: LegacySsnSamples.Encrypt(Digits));
        var bowlerId = await SeedBowlerAsync();
        await using (var db = fixture.CreateDbContext())
        {
            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlerId, "934567892"));
            db.BowlerTaxProfiles.Add(BowlerTaxProfileFactory.CreateWebsiteOwned(bowlerId));
            await db.SaveChangesAsync(ct);
        }

        _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);

        // Act
        await CreateJob().SyncAsync(LegacyId, ct);

        // Assert
        _alerts.ShouldHaveSingleItem().Metadata.ShouldNotBeNull()["Bowlers"].ShouldContain(bowlerId.ToString());
    }

    [Fact(DisplayName = "SyncAsync should still take the Software's SSN when the website holds only the name")]
    public async Task SyncAsync_ShouldReplaceSsn_WhenOnlyNameHeld()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await LegacySoftwareBowlersTable.InsertAsync(_legacyConnection, LegacyId, ssn: LegacySsnSamples.Encrypt(Digits));
        var bowlerId = await SeedBowlerAsync();
        await using (var db = fixture.CreateDbContext())
        {
            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlerId, "934567892"));
            db.BowlerTaxProfiles.Add(BowlerTaxProfileFactory.CreateNameHeld(bowlerId));
            await db.SaveChangesAsync(ct);
        }

        // Act
        await CreateJob().SyncAsync(LegacyId, ct);

        // Assert
        (await ReadSsnAsync(bowlerId)).ShouldNotBeNull().Ssn.Hash.ShouldBe(TestBowlerPii.Hash(Digits).Value);
    }

    [Fact(DisplayName = "SyncAsync should write nothing and send no alert when the Software holds no SSN")]
    public async Task SyncAsync_ShouldDoNothing_WhenSoftwareSsnIsNull()
    {
        // Arrange
        await LegacySoftwareBowlersTable.InsertAsync(_legacyConnection, LegacyId);
        var bowlerId = await SeedBowlerAsync();

        // Act
        await CreateJob().SyncAsync(LegacyId, TestContext.Current.CancellationToken);

        // Assert
        (await ReadSsnAsync(bowlerId)).ShouldBeNull();
    }

    [Fact(DisplayName = "SyncAsync should log a warning and write nothing when the legacy id is not in the Software")]
    public async Task SyncAsync_ShouldWarn_WhenRowMissing()
    {
        // Arrange
        var bowlerId = await SeedBowlerAsync();

        // Act
        await CreateJob().SyncAsync(LegacyId, TestContext.Current.CancellationToken);

        // Assert
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
        (await ReadSsnAsync(bowlerId)).ShouldBeNull();
    }

    [Fact(DisplayName = "SyncAsync should send one alert naming only the legacy id and reason when the SSN is bad")]
    public async Task SyncAsync_ShouldAlert_WhenSsnIsBad()
    {
        // Arrange
        var cipher = LegacySsnSamples.Encrypt("92345678");
        await LegacySoftwareBowlersTable.InsertAsync(_legacyConnection, LegacyId, ssn: cipher);
        await SeedBowlerAsync();
        _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);

        // Act
        await CreateJob().SyncAsync(LegacyId, TestContext.Current.CancellationToken);

        // Assert
        var sent = _alerts.ShouldHaveSingleItem();
        sent.Metadata.ShouldNotBeNull()["NotNineDigits"].ShouldContain("100001");
        SsnLeakAssertions.ShouldHoldNone(sent, ["92345678", cipher]);
    }

    [Fact(DisplayName = "SyncAsync should throw when Key Vault is unavailable, save nothing, and the exception should hold no SSN")]
    public async Task SyncAsync_ShouldThrowWithoutSecret_WhenVaultIsDown()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var cipher = LegacySsnSamples.Encrypt(Digits);
        await LegacySoftwareBowlersTable.InsertAsync(_legacyConnection, LegacyId, ssn: cipher);
        var bowlerId = await SeedBowlerAsync();
        var job = CreateJob(TestBowlerPii.CreateUnavailableEncryptor());

        // Act
        var act = () => job.SyncAsync(LegacyId, ct);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        SsnLeakAssertions.ShouldHoldNone(exception.ToString(), SsnLeakAssertions.SecretsFor(Digits, cipher));
        (await ReadSsnAsync(bowlerId)).ShouldBeNull();
    }
}