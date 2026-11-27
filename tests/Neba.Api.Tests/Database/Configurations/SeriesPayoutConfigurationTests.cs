using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Series;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class SeriesPayoutConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private IEntityType PayoutEntity()
    {
        using var context = fixture.CreateDbContext();
        return context.Model.FindEntityType(typeof(SeriesPayout))!;
    }

    private async Task<Bowler> AddBowlerAsync()
    {
        var bowler = BowlerFactory.Create();
        await using var context = fixture.CreateDbContext();
        context.Bowlers.Add(bowler);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    [Fact(DisplayName = "SeriesPayout should map to series_payouts, keyed by series and position, with one payout per bowler")]
    public void SeriesPayout_ShouldMapTableKeyAndIndex()
    {
        // Arrange
        var entity = PayoutEntity();

        // Act
        string[] bowlerColumns = [SeriesConfiguration.ForeignKeyName, nameof(SeriesPayout.BowlerId)];
        var perBowler = entity.GetIndexes().Single(index => index.Properties.Select(p => p.Name).SequenceEqual(bowlerColumns));

        // Assert
        entity.GetTableName().ShouldBe("series_payouts");
        entity.GetSchema().ShouldBe(AppDbContext.DefaultSchema);
        entity.FindPrimaryKey()!.Properties.Select(p => p.Name)
            .ShouldBe([SeriesConfiguration.ForeignKeyName, nameof(SeriesPayout.Position)]);
        perBowler.IsUnique.ShouldBeTrue();
        entity.FindProperty(nameof(SeriesPayout.Amount))!.GetPrecision().ShouldBe(7);
    }

    [Fact(DisplayName = "SeriesPayout foreign keys should leave the database refusing a Series delete and restrict the bowler")]
    public void SeriesPayout_ShouldConfigureForeignKeyDeleteBehaviors()
    {
        // Arrange
        var entity = PayoutEntity();

        // Act
        var series = entity.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(SeriesAggregate));
        var bowler = entity.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(Bowler));

        // Assert
        series.DeleteBehavior.ShouldBe(DeleteBehavior.ClientCascade);
        bowler.DeleteBehavior.ShouldBe(DeleteBehavior.Restrict);
    }

    [Theory(DisplayName = "A position below one or a negative amount should be rejected")]
    [InlineData("0", "1", TestDisplayName = "position zero")]
    [InlineData("1", "-0.01", TestDisplayName = "negative amount")]
    public async Task Insert_ShouldReject_WhenValueIsOutOfRange(string position, string amount)
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);

        // Act
        var sqlState = await SeriesAdvancementTestData.SqlStateOfAsync(
            () => SeriesAdvancementTestData.InsertPayoutAsync(fixture, seeded, position, amount));

        // Assert
        sqlState.ShouldBe("23514");
    }

    [Fact(DisplayName = "A bowler should have one payout per Series")]
    public async Task Insert_ShouldReject_WhenBowlerAlreadyHasPayout()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPayoutAsync(fixture, seeded);

        // Act
        var sqlState = await SeriesAdvancementTestData.SqlStateOfAsync(
            () => SeriesAdvancementTestData.InsertPayoutAsync(fixture, seeded, position: "2"));

        // Assert
        sqlState.ShouldBe("23505");
    }

    [Theory(DisplayName = "Deleting a Series or a bowler with a payout should be blocked")]
    [InlineData("DELETE FROM app.series", TestDisplayName = "the Series")]
    [InlineData("DELETE FROM app.bowlers", TestDisplayName = "the bowler")]
    public async Task Delete_ShouldBeBlocked_WhenPayoutExists(string sql)
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPayoutAsync(fixture, seeded);

        // Act
        var sqlState = await SeriesAdvancementTestData.SqlStateOfAsync(
            () => SeriesAdvancementTestData.ExecuteSqlAsync(fixture, sql));

        // Assert
        sqlState.ShouldBe("23503");
    }

    // The domain has no payout writes yet, so these tests change the collection through its field.
    private static List<SeriesPayout> PayoutsOf(AppDbContext context, SeriesAggregate series)
        => (List<SeriesPayout>)context.Entry(series).Collection(s => s.Payouts).Metadata.FieldInfo!.GetValue(series)!;

    [Fact(DisplayName = "A payout added to a loaded Series should be inserted, moved to another bowler and, once removed from the collection, deleted")]
    public async Task Payouts_ShouldInsertUpdateAndDeleteThroughTheSeries()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        var other = await AddBowlerAsync();

        // Act
        await using (var insert = fixture.CreateDbContext())
        {
            var series = await insert.Series.Include(s => s.Payouts).SingleAsync(ct);
            PayoutsOf(insert, series).Add(SeriesPayoutFactory.Create(bowlerId: seeded.Bowler.Id));
            await insert.SaveChangesAsync(ct);
        }

        await using (var move = fixture.CreateDbContext())
        {
            var series = await move.Series.Include(s => s.Payouts).SingleAsync(ct);
            series.Payouts.Single().MoveTo(other.Id);
            await move.SaveChangesAsync(ct);
        }

        BowlerId movedTo;
        await using (var read = fixture.CreateDbContext())
        {
            movedTo = (await read.Series.AsNoTracking().Include(s => s.Payouts).SingleAsync(ct)).Payouts.Single().BowlerId;
        }

        await using (var delete = fixture.CreateDbContext())
        {
            var series = await delete.Series.Include(s => s.Payouts).SingleAsync(ct);
            PayoutsOf(delete, series).Clear();
            await delete.SaveChangesAsync(ct);
        }

        // Assert
        movedTo.ShouldBe(other.Id);
        (await SeriesAdvancementTestData.CountAsync(fixture, "series_payouts")).ShouldBe(0);
    }
}
