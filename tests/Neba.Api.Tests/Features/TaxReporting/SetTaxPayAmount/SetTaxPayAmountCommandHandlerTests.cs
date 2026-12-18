using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.CheckFiledEarnings;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.SetTaxPayAmount;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.SetTaxPayAmount;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class SetTaxPayAmountCommandHandlerTests(AppDbContextFixture fixture)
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

    private async Task<ErrorOr<SavedTaxPayAmountDto>> HandleAsync(
        SetTaxPayAmountCommand command, CancellationToken ct, RecordingBackgroundJobScheduler? scheduler = null)
    {
        await using var db = fixture.CreateDbContext();

        return await TaxPayHandlers.Set(db, scheduler).HandleAsync(command, ct);
    }

    [Fact(DisplayName = "HandleAsync should add a row with the current count, reopen the year and write an audit row")]
    public async Task HandleAsync_ShouldAdd()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        await SeedAmountAsync(bowlers[1], ct, complete: true);

        // Act
        var result = await HandleAsync(SetTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0], amount: 250m), ct);

        // Assert
        result.Value.EntryCountWhenSet.ShouldBe(2);
        result.Value.YearReopened.ShouldBeTrue();
        result.Value.EnteredByName.ShouldBe(SetTaxPayAmountCommandFactory.ValidUserName);
        result.Value.EnteredAtUtc.ShouldBe(TaxPayHandlers.Now);
        var (amounts, changes, complete) = await ReadAsync(ct);
        var added = amounts.Single(row => row.BowlerId == bowlers[0]);
        added.Amount.ShouldBe(250m);
        added.Version.ShouldBe(result.Value.Version);
        complete.ShouldBeFalse();
        var change = changes.ShouldHaveSingleItem();
        change.OldAmount.ShouldBeNull();
        change.NewAmount.ShouldBe(250m);
    }

    [Theory(DisplayName = "HandleAsync should reopen the year only when the value changes, and always record the save")]
    [InlineData(1_500, true, TestDisplayName = "A new value")]
    [InlineData(1_000, false, TestDisplayName = "The same value")]
    public async Task HandleAsync_ShouldChange(int amount, bool reopens)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var version = await SeedAmountAsync(bowlers[0], ct, complete: true);

        // Act
        var result = await HandleAsync(
            SetTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0], amount: amount, expectedVersion: version), ct);

        // Assert
        result.Value.YearReopened.ShouldBe(reopens);
        result.Value.Version.ShouldNotBe(version);
        var (amounts, changes, complete) = await ReadAsync(ct);
        amounts.ShouldHaveSingleItem().EntryCountWhenSet.ShouldBe(2);
        complete.ShouldBe(!reopens);
        var change = changes.ShouldHaveSingleItem();
        change.OldAmount.ShouldBe(1_000m);
        change.NewAmount.ShouldBe(amount);
    }

    [Theory(DisplayName = "HandleAsync should answer Conflict and write nothing when the page is out of date")]
    [InlineData("stale", "TaxPay.Amount.ConcurrentChange", TestDisplayName = "An old version")]
    [InlineData("gone", "TaxPay.Amount.ConcurrentChange", TestDisplayName = "The row is gone")]
    [InlineData("add", "TaxPay.Amount.AlreadyExists", TestDisplayName = "Adding over a row")]
    public async Task HandleAsync_ShouldRefuseStalePage(string situation, string code)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        uint? expected = null;

        if (situation != "gone")
        {
            var version = await SeedAmountAsync(bowlers[0], ct);
            expected = situation == "stale" ? version + 1 : null;
        }
        else
        {
            expected = 7;
        }

        // Act
        var result = await HandleAsync(
            SetTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0], amount: 9m, expectedVersion: expected), ct);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        result.FirstError.Code.ShouldBe(code);
        var (amounts, changes, _) = await ReadAsync(ct);
        amounts.ShouldAllBe(row => row.Amount == 1_000m);
        changes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should answer Conflict when another save lands after the version was read")]
    public async Task HandleAsync_ShouldRefuseRace()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var version = await SeedAmountAsync(bowlers[0], ct);
        await using var db = fixture.CreateDbContext();
        // The handler's query returns this tracked row, so its early compare passes and the database must refuse.
        await db.TaxPayAmounts.SingleAsync(ct);
        await db.Database.ExecuteSqlRawAsync("UPDATE financial.tax_pay_amounts SET amount = 1200", ct);

        // Act
        var result = await TaxPayHandlers.Set(db).HandleAsync(
            SetTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0], amount: 1_500m, expectedVersion: version), ct);

        // Assert
        result.FirstError.Code.ShouldBe(TaxPayErrors.AmountConcurrentChange.Code);
        var (amounts, changes, _) = await ReadAsync(ct);
        amounts.ShouldHaveSingleItem().Amount.ShouldBe(1_200m);
        changes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should answer NotFound for an unknown bowler")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await HandleAsync(SetTaxPayAmountCommandFactory.Create(), ct);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Theory(DisplayName = "HandleAsync should refuse adding a deceased bowler but allow changing their amount")]
    [InlineData(false, TestDisplayName = "Adding")]
    [InlineData(true, TestDisplayName = "Changing")]
    public async Task HandleAsync_ShouldHandleDeceased(bool hasRow)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        uint? version = hasRow ? await SeedAmountAsync(bowlers[0], ct) : null;

        await using (var db = fixture.CreateDbContext())
        {
            var bowler = await db.Bowlers.SingleAsync(b => b.Id == bowlers[0], ct);
            bowler.MarkDeceased();
            await db.SaveChangesAsync(ct);
        }

        // Act
        var result = await HandleAsync(
            SetTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0], amount: 9m, expectedVersion: version), ct);

        // Assert
        result.IsError.ShouldBe(!hasRow);

        if (!hasRow)
        {
            result.FirstError.Code.ShouldBe("TaxPay.Bowler.NotSelectable");
        }
    }

    [Theory(DisplayName = "HandleAsync should ask for the filed-return check only when a sent 1099-NEC exists")]
    [InlineData("1099-nec", 1, TestDisplayName = "A sent NEC return")]
    [InlineData("1099-misc", 0, TestDisplayName = "A sent MISC return only")]
    [InlineData(null, 0, TestDisplayName = "No return")]
    public async Task HandleAsync_ShouldQueueFiledCheck(string? form, int expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var scheduler = new RecordingBackgroundJobScheduler();

        if (form is not null)
        {
            await SeedSentReturnAsync(bowlers[0], TaxForm.FromName(form), ct);
        }

        // Act
        await HandleAsync(SetTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0]), ct, scheduler);

        // Assert
        scheduler.EnqueuedOnce.Count.ShouldBe(expected);
        scheduler.EnqueuedOnce.ShouldAllBe(job => job.Job is CheckFiledEarningsJob);
    }

    [Fact(DisplayName = "HandleAsync should log no amount or name")]
    public async Task HandleAsync_ShouldLogIdsOnly()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(ct);
        var logger = new FakeLogger<SetTaxPayAmountCommandHandler>();
        await using var db = fixture.CreateDbContext();

        // Act
        await TaxPayHandlers.Set(db, logger: logger).HandleAsync(
            SetTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0], amount: 4_821.37m), ct);

        // Assert
        var message = logger.Collector.GetSnapshot().ShouldHaveSingleItem().Message;
        message.ShouldContain(bowlers[0].ToString());
        message.ShouldNotContain("4821");
        message.ShouldNotContain(SetTaxPayAmountCommandFactory.ValidUserName);
    }

    [Fact(DisplayName = "HandleAsync should refuse a caller with no user ID and change nothing")]
    public async Task HandleAsync_ShouldRefuse_WhenCallerHasNoUserId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await HandleAsync(SetTaxPayAmountCommandFactory.Create(caller: new FilingCaller(null, SetTaxPayAmountCommandFactory.ValidUserName)), ct);

        // Assert
        result.FirstError.Code.ShouldBe(TaxPayErrors.NotAuthorized.Code);
        (await ReadAsync(ct)).Amounts.ShouldBeEmpty();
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
        var result = await TaxPayHandlers.Set(db, locks: locks.Object).HandleAsync(SetTaxPayAmountCommandFactory.Create(bowlerId: bowlers[0]), ct);

        // Assert
        result.FirstError.Code.ShouldBe(TaxPayErrors.AmountConcurrentChange.Code);
        db.ChangeTracker.Entries().ShouldBeEmpty();
    }
}