using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class SeriesPrizeConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private IEntityType PrizeEntity()
    {
        using var context = fixture.CreateDbContext();
        return context.Model.FindEntityType(typeof(SeriesPrize))!;
    }

    [Fact(DisplayName = "SeriesPrize should map to series_prizes, keyed by series and position, with a numeric(7,2) amount that cascades from the Series")]
    public void SeriesPrize_ShouldMapTableKeyAndForeignKey()
    {
        // Arrange
        var entity = PrizeEntity();

        // Act
        var amount = entity.FindProperty(nameof(SeriesPrize.Amount))!;
        var series = entity.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(SeriesAggregate));

        // Assert
        entity.GetTableName().ShouldBe("series_prizes");
        entity.GetSchema().ShouldBe(AppDbContext.DefaultSchema);
        entity.FindPrimaryKey()!.Properties.Select(p => p.Name)
            .ShouldBe([SeriesConfiguration.ForeignKeyName, nameof(SeriesPrize.Position)]);
        amount.GetPrecision().ShouldBe(7);
        amount.GetScale().ShouldBe(2);
        series.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
    }

    [Fact(DisplayName = "A prize amount of zero should round-trip")]
    public async Task RoundTrip_ShouldPersistZeroAmount()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPrizeAsync(fixture, seeded, position: "7", amount: "0");

        // Act
        await using var read = fixture.CreateDbContext();
        var loaded = await read.Series.AsNoTracking().Include(s => s.PrizeFund).SingleAsync(TestContext.Current.CancellationToken);

        // Assert
        var prize = loaded.PrizeFund.Single();
        prize.Position.ShouldBe(7);
        prize.Amount.ShouldBe(0m);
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
            () => SeriesAdvancementTestData.InsertPrizeAsync(fixture, seeded, position, amount));

        // Assert
        sqlState.ShouldBe("23514");
    }

    [Fact(DisplayName = "A position should have one prize per Series")]
    public async Task Insert_ShouldReject_WhenPositionAlreadyHasPrize()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPrizeAsync(fixture, seeded);

        // Act
        var sqlState = await SeriesAdvancementTestData.SqlStateOfAsync(
            () => SeriesAdvancementTestData.InsertPrizeAsync(fixture, seeded, amount: "1"));

        // Assert
        sqlState.ShouldBe("23505");
    }

    [Fact(DisplayName = "Deleting a Series should delete its prizes")]
    public async Task DeleteSeries_ShouldCascadeToPrizes()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPrizeAsync(fixture, seeded);

        // Act
        await SeriesAdvancementTestData.ExecuteSqlAsync(fixture, "DELETE FROM app.series");

        // Assert
        (await SeriesAdvancementTestData.CountAsync(fixture, "series_prizes")).ShouldBe(0);
    }
}
