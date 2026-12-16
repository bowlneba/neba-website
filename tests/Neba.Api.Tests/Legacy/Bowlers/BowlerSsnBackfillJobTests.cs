using System.Diagnostics.CodeAnalysis;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Identity;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Tests.Encryption;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;

namespace Neba.Api.Tests.Legacy.Bowlers;

[IntegrationTest]
[Component("Legacy")]
[Collection(nameof(LegacyDatabasesTestScope))]
public sealed class BowlerSsnBackfillJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly FakeLogger<BowlerSsnBackfillJob> _logger = new();
    private readonly FakeLogger<LegacyBowlerSsnImport> _importLogger = new();
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly List<DiscordAlert> _alerts = [];
    private readonly ActorRecordingAuditLog _auditLog = new();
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
            nameof(BowlerSsnBackfillJobTests), LegacySoftwareBowlersTable.CreateAsync);
        await _legacyDatabase.ResetAsync();
        _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private BowlerSsnBackfillJob CreateJob()
        => new(
            _legacyConnection,
            new LegacyBowlerSsnImport(
                _dbContext,
                new BowlerSsnStore(_dbContext, _auditLog),
                LegacySsnSamples.CreateDecryptor(),
                TestBowlerPii.CreateHasher(),
                TestBowlerPii.CreateEncryptor(_keyWrapper),
                _importLogger,
                TinTestServices.Profiles(_dbContext),
                TimeProvider.System),
            _notifier.Object,
            _logger);

    private async Task SeedAsync(int legacyId, string ssn, bool onWebsite = true, DateTime? updatedAt = null)
    {
        await LegacySoftwareBowlersTable.InsertAsync(_legacyConnection, legacyId, updatedAt: updatedAt, ssn: ssn);

        if (onWebsite)
        {
            await using var db = fixture.CreateDbContext();
            db.Bowlers.Add(BowlerFactory.Create(legacyId: legacyId));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }

    private async Task<int> SavedCountAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.Set<BowlerSsn>().CountAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "RunAsync with dryRun should report problems by legacy id and write nothing")]
    public async Task RunAsync_ShouldWriteNothing_WhenDryRun()
    {
        // Arrange
        await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"));
        await SeedAsync(100_002, LegacySsnSamples.Encrypt("92222222"));
        await SeedAsync(100_003, LegacySsnSamples.Encrypt("933333333"), onWebsite: false);

        // Act
        await CreateJob().RunAsync(dryRun: true, TestContext.Current.CancellationToken);

        // Assert
        (await SavedCountAsync()).ShouldBe(0);
        _keyWrapper.Wraps.ShouldBe(0);
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe(LegacyBowlerSsnAlerts.DryRunTitle);
        var fields = alert.Metadata.ShouldNotBeNull();
        fields["NotNineDigits"].ShouldContain("100002");
        fields["NoWebsiteBowler"].ShouldContain("100003");
    }

    [Fact(DisplayName = "RunAsync should save every valid Software SSN")]
    public async Task RunAsync_ShouldSaveAllValid()
    {
        // Arrange
        await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"));
        await SeedAsync(100_002, LegacySsnSamples.Encrypt("922222222"));
        await SeedAsync(100_003, LegacySsnSamples.Encrypt("933333333"));
        await SeedAsync(100_004, LegacySsnSamples.Encrypt("94444444"));

        // Act
        await CreateJob().RunAsync(dryRun: false, TestContext.Current.CancellationToken);

        // Assert
        (await SavedCountAsync()).ShouldBe(3);
    }

    [Fact(DisplayName = "A second run should write nothing and make no wrap calls")]
    public async Task RunAsync_ShouldMakeNoVaultCalls_WhenRerun()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"));
        await CreateJob().RunAsync(dryRun: false, ct);
        var records = _auditLog.Actors.Count;
        _dbContext.ChangeTracker.Clear();

        // Act
        await CreateJob().RunAsync(dryRun: false, ct);

        // Assert
        _keyWrapper.Wraps.ShouldBe(1);
        _keyWrapper.Unwraps.ShouldBe(0);
        _auditLog.Actors.Count.ShouldBe(records);
    }

    [Fact(DisplayName = "The report should hold legacy ids and counts only")]
    public async Task RunAsync_ShouldReportIdsAndCountsOnly()
    {
        // Arrange
        var good = LegacySsnSamples.Encrypt("911111111");
        var bad = LegacySsnSamples.Encrypt("92222222");
        await SeedAsync(100_001, good);
        await SeedAsync(100_002, bad);

        // Act
        await CreateJob().RunAsync(dryRun: false, TestContext.Current.CancellationToken);

        // Assert
        string[] secrets = [.. SsnLeakAssertions.SecretsFor("911111111", good), "92222222", bad];
        var logs = _logger.Collector.GetSnapshot()
            .Concat(_importLogger.Collector.GetSnapshot())
            .Select(record => record.Message)
            .ToList();
        logs.ShouldContain(message => message.Contains("NotNineDigits", StringComparison.Ordinal) && message.Contains("100002", StringComparison.Ordinal));
        SsnLeakAssertions.ShouldHoldNone(string.Join('\n', logs), secrets);
        SsnLeakAssertions.ShouldHoldNone(_alerts.ShouldHaveSingleItem(), secrets);
    }

    [Fact(DisplayName = "RunAsync should read every row with an SSN, whatever its update time")]
    public async Task RunAsync_ShouldIgnoreUpdateTime()
    {
        // Arrange
        await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"), updatedAt: new DateTime(2010, 1, 1, 0, 0, 0, DateTimeKind.Unspecified));

        // Act
        await CreateJob().RunAsync(dryRun: false, TestContext.Current.CancellationToken);

        // Assert
        (await SavedCountAsync()).ShouldBe(1);
    }

    [Fact(DisplayName = "RunAsync should keep the actor already set")]
    public async Task RunAsync_ShouldKeepActor_WhenAlreadySet()
    {
        // Arrange
        await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"));
        using var actor = AmbientActorContext.SetActor("user-1");

        // Act
        await CreateJob().RunAsync(dryRun: false, TestContext.Current.CancellationToken);

        // Assert
        _auditLog.Actors.ShouldHaveSingleItem().ShouldBe("user-1");
    }

    [Fact(DisplayName = "RunAsync should audit as ssn-backfill when no actor is set")]
    public async Task RunAsync_ShouldUseFallbackActor_WhenNoneIsSet()
    {
        // Arrange
        await SeedAsync(100_001, LegacySsnSamples.Encrypt("911111111"));

        // Act
        await CreateJob().RunAsync(dryRun: false, TestContext.Current.CancellationToken);

        // Assert
        _auditLog.Actors.ShouldHaveSingleItem().ShouldBe(BowlerSsnBackfillJob.FallbackActorId);
        AmbientActorContext.ActorId.ShouldBeNull();
    }

    // Keeps who the ambient actor was at each audit call.
    private sealed class ActorRecordingAuditLog : IBowlerSsnAuditLog
    {
        public List<string?> Actors { get; } = [];

        public Task RecordWrittenAsync(BowlerId bowlerId, BowlerSsnChange change, CancellationToken cancellationToken)
        {
            Actors.Add(AmbientActorContext.ActorId);

            return Task.CompletedTask;
        }
    }
}