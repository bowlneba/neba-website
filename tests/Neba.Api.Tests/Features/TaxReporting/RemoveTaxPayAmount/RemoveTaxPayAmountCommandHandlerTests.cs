using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.CheckFiledEarnings;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.RemoveTaxPayAmount;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class RemoveTaxPayAmountCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    // A singles tournament with two entries, so the year's count is 2.
    private async Task<IReadOnlyList<BowlerId>> SeedAsync(CancellationToken ct)
    {
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var bowlers = await TaxPaySeed.SeedBowlersAsync(fixture, 2, ct);
        await TaxPaySeed.SeedTournamentAsync(
            fixture, season, new DateOnly(2026, 6, 14), ct, squads: [bowlers], type: TournamentType.Singles);

        return bowlers;
    }

    private async Task<uint> SeedAmountAsync(BowlerId bowlerId, CancellationToken ct, decimal amount = 1_000m, bool complete = false)
    {
        var row = TaxPayAmountFactory.Create(bowlerId: bowlerId, amount: amount);

        await using var db = fixture.CreateDbContext();
        db.TaxPayAmounts.Add(row);

        if (complete)
        {
            db.TaxPayYears.Add(TaxPayYearFactory.Create(taxYear: 2026));
        }

        await db.SaveChangesAsync(ct);

        return row.Version;
    }

    private async Task SeedSentReturnAsync(BowlerId bowlerId, TaxForm form, CancellationToken ct)
    {
        var prepare = TaxFilingFactory.Create(form: form);
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File, form: form);
        var row = TaxReturnFactory.CreateFiled(file, prepare, bowlerId);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);
    }

    private async Task<(IReadOnlyList<TaxPayAmount> Amounts, IReadOnlyList<TaxPayAmountChange> Changes, bool Complete)> ReadAsync(
        CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return (
            await db.TaxPayAmounts.AsNoTracking().ToListAsync(ct),
            await db.TaxPayAmountChanges.AsNoTracking().ToListAsync(ct),
            await db.TaxPayYears.AnyAsync(ct));
    }

    private async Task<ErrorOr<Deleted>> HandleAsync(
        RemoveTaxPayAmountCommand command, CancellationToken ct, RecordingBackgroundJobScheduler? scheduler = null)
    {
        await using var db = fixture.CreateDbContext();

        return await TaxPayHandlers.Remove(db, scheduler).HandleAsync(command, ct);
    }

    [Fact(DisplayName = "HandleAsync should delete the row, reopen the year, record it and ask for the filed-return check")]
    public async Task HandleAsync_ShouldRemove()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var version = await SeedAmountAsync(bowlers[0], ct, complete: true);
        await SeedSentReturnAsync(bowlers[0], TaxForm.Nec1099, ct);
        var scheduler = new RecordingBackgroundJobScheduler();

        // Act
        var result = await HandleAsync(
            RemoveTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0], version: version), ct, scheduler);

        // Assert
        result.IsError.ShouldBeFalse();
        var (amounts, changes, complete) = await ReadAsync(ct);
        amounts.ShouldBeEmpty();
        complete.ShouldBeFalse();
        var change = changes.ShouldHaveSingleItem();
        change.OldAmount.ShouldBe(1_000m);
        change.NewAmount.ShouldBeNull();
        change.EntryCount.ShouldBe(2);
        scheduler.EnqueuedOnce.ShouldHaveSingleItem().Job.ShouldBeOfType<CheckFiledEarningsJob>();
    }

    [Fact(DisplayName = "HandleAsync should succeed and change nothing when the row is already gone")]
    public async Task HandleAsync_ShouldSucceed_WhenGone()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        await using (var db = fixture.CreateDbContext())
        {
            db.TaxPayYears.Add(TaxPayYearFactory.Create(taxYear: 2026));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var result = await HandleAsync(RemoveTaxPayAmountCommandFactory.Create(), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var (_, changes, complete) = await ReadAsync(ct);
        changes.ShouldBeEmpty();
        complete.ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync should answer Conflict when the version is stale")]
    public async Task HandleAsync_ShouldRefuseStaleVersion()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var version = await SeedAmountAsync(bowlers[0], ct);

        // Act
        var result = await HandleAsync(
            RemoveTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0], version: version + 1), ct);

        // Assert
        result.FirstError.Code.ShouldBe(TaxPayErrors.AmountConcurrentChange.Code);
        (await ReadAsync(ct)).Amounts.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "HandleAsync should refuse a caller with no user ID and change nothing")]
    public async Task HandleAsync_ShouldRefuse_WhenCallerHasNoUserId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await HandleAsync(RemoveTaxPayAmountCommandFactory.Create(caller: new FilingCaller(null, SetTaxPayAmountCommandFactory.ValidUserName)), ct);

        // Assert
        result.FirstError.Code.ShouldBe(TaxPayErrors.NotAuthorized.Code);
    }

    [Fact(DisplayName = "HandleAsync should answer Conflict while another pay write holds the year's lock")]
    public async Task HandleAsync_ShouldAnswerConflict_WhenYearIsLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxPaySeed.SeedBowlersAsync(fixture, 1, ct);
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync(TaxPayLock.Key(2026), TaxPayLock.RequestWait, ct)).ReturnsAsync((IDisposable?)null);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await TaxPayHandlers.Remove(db, locks: locks.Object).HandleAsync(RemoveTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0]), ct);

        // Assert
        result.FirstError.Code.ShouldBe(TaxPayErrors.AmountConcurrentChange.Code);
        db.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should log the removal and that the year reopened")]
    public async Task HandleAsync_ShouldLogRemoval()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var version = await SeedAmountAsync(bowlers[0], ct, complete: true);
        var logger = new FakeLogger<RemoveTaxPayAmountCommandHandler>();
        await using var db = fixture.CreateDbContext();

        // Act
        await TaxPayHandlers.Remove(db, logger: logger)
            .HandleAsync(RemoveTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0], version: version), ct);

        // Assert
        var record = logger.Collector.LatestRecord;
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldBe($"Bowler {bowlers[0]}: pay of tax year 2026 removed. Year reopened: True.");
    }
}