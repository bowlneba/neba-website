using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxPayAmountConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<BowlerId> SeedBowlerAsync(CancellationToken ct)
        => (await TaxPaySeed.SeedBowlersAsync(fixture, 1, ct))[0];

    private async Task<TaxPayAmount> SeedAmountAsync(CancellationToken ct)
    {
        var amount = TaxPayAmountFactory.Create(bowlerId: await SeedBowlerAsync(ct), amount: 1_234.56m);

        await using var db = fixture.CreateDbContext();
        db.TaxPayAmounts.Add(amount);
        await db.SaveChangesAsync(ct);

        return amount;
    }

    [Fact(DisplayName = "Every column of a pay amount should read back")]
    public async Task Save_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var amount = await SeedAmountAsync(ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var saved = await db.TaxPayAmounts.SingleAsync(ct);

        // Assert
        saved.ShouldSatisfyAllConditions(
            () => saved.Id.ShouldBe(amount.Id),
            () => saved.BowlerId.ShouldBe(amount.BowlerId),
            () => saved.TaxYear.ShouldBe(amount.TaxYear),
            () => saved.Amount.ShouldBe(1_234.56m),
            () => saved.EntryCountWhenSet.ShouldBe(amount.EntryCountWhenSet),
            () => saved.EnteredBy.ShouldBe(amount.EnteredBy),
            () => saved.EnteredByName.ShouldBe(amount.EnteredByName),
            () => saved.EnteredAtUtc.ShouldBe(amount.EnteredAtUtc),
            () => saved.Version.ShouldBeGreaterThan(0u));
    }

    [Fact(DisplayName = "A second row for the same bowler and year should be refused")]
    public async Task Save_ShouldRefuseDuplicate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var amount = await SeedAmountAsync(ct);
        await using var db = fixture.CreateDbContext();
        db.TaxPayAmounts.Add(TaxPayAmountFactory.Create(bowlerId: amount.BowlerId));

        // Act
        Task act() => db.SaveChangesAsync(ct);

        // Assert
        await Should.ThrowAsync<UniqueConstraintException>(act);
    }

    [Fact(DisplayName = "A row for an unknown bowler should be refused")]
    public async Task Save_ShouldRefuseUnknownBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateDbContext();
        db.TaxPayAmounts.Add(TaxPayAmountFactory.Create());

        // Act
        Task act() => db.SaveChangesAsync(ct);

        // Assert
        await Should.ThrowAsync<ReferenceConstraintException>(act);
    }

    [Fact(DisplayName = "Saving should move the version and read it back onto the row")]
    public async Task SaveChanges_ShouldMoveVersion()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var added = await SeedAmountAsync(ct);
        var first = added.Version;
        await using var db = fixture.CreateDbContext();
        var row = await db.TaxPayAmounts.SingleAsync(ct);
        row.ChangeAmount(2_000m, FilingActorFactory.Create(), 41, TaxFilingSeed.Now);

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        first.ShouldBeGreaterThan(0u);
        row.Version.ShouldNotBe(first);
        await using var read = fixture.CreateDbContext();
        (await read.TaxPayAmounts.Select(pay => pay.Version).SingleAsync(ct)).ShouldBe(row.Version);
    }

    // The pages send the version they loaded. EF must use it in the WHERE, not the one just read.
    [Theory(DisplayName = "A client-sent original version should be used for the update and the delete")]
    [InlineData(false, TestDisplayName = "Update")]
    [InlineData(true, TestDisplayName = "Delete")]
    public async Task SaveChanges_ShouldRefuseStaleClientVersion(bool delete)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pageVersion = (await SeedAmountAsync(ct)).Version;

        await using (var other = fixture.CreateDbContext())
        {
            var row = await other.TaxPayAmounts.SingleAsync(ct);
            row.ChangeAmount(2_000m, FilingActorFactory.Create(), 41, TaxFilingSeed.Now);
            await other.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();
        var stale = await db.TaxPayAmounts.SingleAsync(ct);
        db.Entry(stale).Property(pay => pay.Version).OriginalValue = pageVersion;

        if (delete)
        {
            db.TaxPayAmounts.Remove(stale);
        }
        else
        {
            stale.ChangeAmount(3_000m, FilingActorFactory.Create(), 41, TaxFilingSeed.Now);
        }

        // Act
        Task act() => db.SaveChangesAsync(ct);

        // Assert
        await Should.ThrowAsync<DbUpdateConcurrencyException>(act);
    }

    [Fact(DisplayName = "A bowler with a pay amount should not be deletable")]
    public async Task DeleteBowler_ShouldBeRefused()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var amount = await SeedAmountAsync(ct);
        await using var db = fixture.CreateDbContext();

        // Act
        Task act() => db.Database.ExecuteSqlRawAsync(
            "DELETE FROM app.bowlers WHERE domain_id = {0}", [amount.BowlerId.ToString()], ct);

        // Assert
        await Should.ThrowAsync<ReferenceConstraintException>(act);
    }
}
