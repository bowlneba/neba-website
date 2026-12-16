using System.Diagnostics.CodeAnalysis;

using Dapper;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.Sync;
using Neba.Api.Tests.Encryption;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Legacy.Sync;

[IntegrationTest]
[Component("Legacy")]
[Collection(nameof(LegacyDatabasesTestScope))]
public sealed class BowlerSsnWeeklySyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private static readonly DateTime Since = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Unspecified);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly RecordingBowlerSsnAuditLog _auditLog = new();
    private readonly CountingKeyWrapper _keyWrapper = new(TestBowlerPii.CreateKeyWrapper());

    // Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;

    private SqlConnection _legacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(
            nameof(BowlerSsnWeeklySyncJobTests), LegacySoftwareBowlersTable.CreateAsync);
        await _legacyDatabase.ResetAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private BowlerSsnWeeklySyncJob CreateJob()
        => new(
            _legacyConnection,
            new LegacyBowlerSsnImport(
                _dbContext,
                new BowlerSsnStore(_dbContext, _auditLog),
                LegacySsnSamples.CreateDecryptor(),
                TestBowlerPii.CreateHasher(),
                TestBowlerPii.CreateEncryptor(_keyWrapper),
                new FakeLogger<LegacyBowlerSsnImport>(),
                TinTestServices.Profiles(_dbContext),
                TimeProvider.System),
            new BowlerSsnStore(_dbContext, _auditLog),
            _notifier.Object,
            _dbContext,
            TinTestServices.Alerts(_dbContext, _notifier.Object));

    private async Task<BowlerId> SeedAsync(int legacyId, string? ssn, DateTime? updatedAt = null)
    {
        await LegacySoftwareBowlersTable.InsertAsync(
            _legacyConnection, legacyId, updatedAt: updatedAt ?? Since.AddDays(1), ssn: ssn);

        var bowler = BowlerFactory.Create(legacyId: legacyId);
        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler.Id;
    }

    [Fact(DisplayName = "SyncAsync should read an owned SSN outside the window, record the difference and alert")]
    public async Task SyncAsync_ShouldCompareOwnedSsnOutsideWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"), Since.AddDays(-30));
        await CreateJob().SyncAsync(Since.AddDays(-60), ct);
        _dbContext.ChangeTracker.Clear();
        await using (var db = fixture.CreateDbContext())
        {
            db.BowlerTaxProfiles.Add(BowlerTaxProfileFactory.CreateWebsiteOwned(id));
            await db.SaveChangesAsync(ct);
        }

        await SetSoftwareSsnAsync(100_001, LegacySsnSamples.Encrypt("933333333"));
        var alerts = new List<DiscordAlert>();
        _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => alerts.Add(alert))
            .Returns(Task.CompletedTask);

        // Act
        await CreateJob().SyncAsync(Since, ct);

        // Assert
        await using var reading = fixture.CreateDbContext();
        (await reading.Set<BowlerSsn>().AsNoTracking().SingleAsync(ct)).Ssn.Hash.ShouldBe(TestBowlerPii.Hash("911111111").Value);
        (await reading.Set<BowlerTaxDifference>().Select(d => d.Field).ToListAsync(ct)).ShouldBe([OwnedField.Ssn]);
        alerts.ShouldHaveSingleItem().Metadata.ShouldNotBeNull()["Bowlers"].ShouldContain($"{id}: ssn");
    }

    // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
    private Task SetSoftwareSsnAsync(int legacyId, string ssn, DateTime? updatedAt = null)
        => _legacyConnection.ExecuteAsync(
            "UPDATE Bowlers SET SSN = @Ssn, Audit_UpdatedTimestamp = COALESCE(@UpdatedAt, Audit_UpdatedTimestamp) WHERE Id = @Id",
            new { Id = legacyId, Ssn = ssn, UpdatedAt = updatedAt });
#pragma warning restore DAP005

    private async Task<List<BowlerId>> SavedAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.Set<BowlerSsn>().AsNoTracking()
            .Select(ssn => ssn.BowlerId)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "SyncAsync should leave a stored SSN alone when the row was not updated since the since value")]
    public async Task SyncAsync_ShouldReadStoredBowlersInWindowOnly()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"), Since.AddSeconds(-1));
        await SeedAsync(100_002, LegacySsnSamples.Encrypt("922222222"), Since);
        await CreateJob().SyncAsync(Since.AddDays(-1), ct);
        _dbContext.ChangeTracker.Clear();
        await SetSoftwareSsnAsync(100_001, LegacySsnSamples.Encrypt("933333333"));
        await SetSoftwareSsnAsync(100_002, LegacySsnSamples.Encrypt("944444444"));
        var records = _auditLog.Records.Count;

        // Act
        await CreateJob().SyncAsync(Since, ct);

        // Assert
        _auditLog.Records.Count.ShouldBe(records + 1);
    }

    [Fact(DisplayName = "SyncAsync should import an older row for a bowler the website has no SSN for")]
    public async Task SyncAsync_ShouldImportOlderRow_WhenWebsiteHasNoSsn()
    {
        // Arrange
        var older = await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"), Since.AddDays(-30));

        // Act
        await CreateJob().SyncAsync(Since, TestContext.Current.CancellationToken);

        // Assert
        (await SavedAsync()).ShouldBe([older]);
    }

    [Fact(DisplayName = "SyncAsync should import a bowler rejected as a duplicate once the other bowler's SSN is corrected")]
    public async Task SyncAsync_ShouldImportRejectedDuplicate_WhenHolderIsCorrected()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var shared = LegacySsnSamples.Encrypt("911111111");
        var holder = await SeedAsync(100_001, shared, Since.AddDays(-30));
        await CreateJob().SyncAsync(Since.AddDays(-60), ct);
        _dbContext.ChangeTracker.Clear();
        var rejected = await SeedAsync(100_002, shared, Since.AddDays(-30));
        _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        await CreateJob().SyncAsync(Since, ct);
        _dbContext.ChangeTracker.Clear();
        await SetSoftwareSsnAsync(100_001, LegacySsnSamples.Encrypt("922222222"), Since.AddDays(1));
        await CreateJob().SyncAsync(Since, ct);
        _dbContext.ChangeTracker.Clear();

        // Act
        await CreateJob().SyncAsync(Since.AddDays(7), ct);

        // Assert
        (await SavedAsync()).ShouldBe([holder, rejected], ignoreOrder: true);
    }

    [Fact(DisplayName = "SyncAsync should skip rows with no SSN")]
    public async Task SyncAsync_ShouldSkipNullSsn()
    {
        // Arrange
        await SeedAsync(100_001, ssn: null);

        // Act
        await CreateJob().SyncAsync(Since, TestContext.Current.CancellationToken);

        // Assert
        (await SavedAsync()).ShouldBeEmpty();
        _notifier.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should send one alert grouping problems by reason, with legacy ids only")]
    public async Task SyncAsync_ShouldSendOneAlert()
    {
        // Arrange
        var bad = LegacySsnSamples.Encrypt("92345678");
        const string undecryptable = "not-a-ciphertext";
        await SeedAsync(100_001, bad);
        await SeedAsync(100_002, undecryptable);
        var good = await SeedAsync(100_003, LegacySsnSamples.Encrypt("933333333"));
        var alerts = new List<DiscordAlert>();
        _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => alerts.Add(alert))
            .Returns(Task.CompletedTask);

        // Act
        await CreateJob().SyncAsync(Since, TestContext.Current.CancellationToken);

        // Assert
        var sent = alerts.ShouldHaveSingleItem();
        var fields = sent.Metadata.ShouldNotBeNull();
        fields["NotNineDigits"].ShouldContain("100001");
        fields["Undecryptable"].ShouldContain("100002");
        SsnLeakAssertions.ShouldHoldNone(sent, ["92345678", bad, undecryptable, "933333333"]);
        (await SavedAsync()).ShouldBe([good]);
    }

    [Fact(DisplayName = "A second run should write nothing and make no wrap calls")]
    public async Task SyncAsync_ShouldBeIdempotent()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"));
        await CreateJob().SyncAsync(Since, ct);
        var wraps = _keyWrapper.Wraps;
        var records = _auditLog.Records.Count;
        _dbContext.ChangeTracker.Clear();

        // Act
        await CreateJob().SyncAsync(Since, ct);

        // Assert
        wraps.ShouldBe(1);
        _keyWrapper.Wraps.ShouldBe(wraps);
        _auditLog.Records.Count.ShouldBe(records);
    }
}