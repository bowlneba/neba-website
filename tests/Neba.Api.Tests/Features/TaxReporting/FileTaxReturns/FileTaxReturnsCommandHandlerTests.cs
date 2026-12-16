using Moq;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Features.TaxReporting.FileTaxReturns;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class FileTaxReturnsCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly RecordingTaxFilingAuditLog _audit = new();
    private readonly StubStoredSessionReader _sessions = new()
    {
        Record = StoredRefreshTokenFactory.Create(twoFactorCodeAcceptedAt: TaxFilingSeed.Now),
    };

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private FileTaxReturnsCommandHandler Handler(AppDbContext db)
        => new(db, TaxFilingSeed.Lock(), new FilingActorReader(_sessions),
            TaxFilingSeed.Reader(db, TaxFilingSeed.Filer().Object),
            new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)),
            _audit, _scheduler, TaxFilingSeed.Clock());

    private static FileTaxReturnsCommand Command(int expected = 1)
        => new(TaxForm.Misc1099, TaxFilingSeed.Year, expected, new FilingCaller(Ulid.NewUlid(), "staff@example.com"));

    private async Task DraftAsync(CancellationToken ct)
        => await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);

    [Fact(DisplayName = "A second File should be refused while the first is queued, and only one job should exist")]
    public async Task HandleAsync_ShouldRefuseSecondFile()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await DraftAsync(ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        await Handler(first).HandleAsync(Command(), ct);

        // Act
        var result = await Handler(second).HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.Running);
        _scheduler.Enqueued.OfType<FileTaxReturnsJob>().Count().ShouldBe(1);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).Count(f => f.Kind == TaxFilingKind.File).ShouldBe(1);
    }

    [Fact(DisplayName = "File should refuse when another request holds the lock")]
    public async Task HandleAsync_ShouldRefuse_WhenLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await DraftAsync(ct);
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync("tax-filing:1099-misc:2026", FilingLock.RequestWait, ct))
            .ReturnsAsync((IDisposable?)null);
        await using var db = fixture.CreateDbContext();
        var handler = new FileTaxReturnsCommandHandler(
            db, new FilingLock(locks.Object), new FilingActorReader(_sessions),
            TaxFilingSeed.Reader(db, TaxFilingSeed.Filer().Object),
            new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)), _audit, _scheduler, TaxFilingSeed.Clock());

        // Act
        var result = await handler.HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.Busy);
        _scheduler.Enqueued.ShouldBeEmpty();
    }

    [Fact(DisplayName = "File should refuse a count that differs from what staff saw")]
    public async Task HandleAsync_ShouldRefuseCountDifference()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await DraftAsync(ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(expected: 2), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.CountDiffers);
        _scheduler.Enqueued.ShouldBeEmpty();
    }

    [Fact(DisplayName = "File should refuse a user whose stored session has no two-factor code")]
    public async Task HandleAsync_ShouldRefuseWithoutStoredCode()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await DraftAsync(ct);
        _sessions.Record = StoredRefreshTokenFactory.Create();
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingErrors.NotAuthorized);
        _scheduler.Enqueued.ShouldBeEmpty();
    }
}
