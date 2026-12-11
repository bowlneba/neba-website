using System.Globalization;

using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Memberships;
using Neba.Api.Features.Memberships.ListMembershipYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Stats;

namespace Neba.Api.Tests.Features.Memberships.ListMembershipYears;

[IntegrationTest]
[Component("Memberships")]
public sealed class ListMembershipYearsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task<IReadOnlyCollection<MembershipYearDto>> ListAsync(string nowUtc)
    {
        await using var db = fixture.CreateDbContext();
        var handler = new ListMembershipYearsQueryHandler(
            new MembershipYearReader(db),
            new FakeTimeProvider(DateTimeOffset.Parse(nowUtc, CultureInfo.InvariantCulture)));

        return await handler.HandleAsync(new ListMembershipYearsQuery(), TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "HandleAsync should list the years from the first yearly membership to the current one")]
    public async Task HandleAsync_ShouldListFromFirstYearlyMembership()
    {
        // Arrange
        await using (var db = fixture.CreateDbContext())
        {
            db.Bowlers.Add(BowlerFactory.Create()
                .WithMembership(MembershipType.New, new DateOnly(2023, 3, 1))
                // A temporary type never adds a year.
                .WithMembership(MembershipType.Guest, new DateOnly(2020, 3, 1), new DateOnly(2020, 3, 2)));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Act
        var years = await ListAsync("2026-06-15T12:00:00Z");

        // Assert
        years.Select(year => year.Year).ShouldBe([2026, 2025, 2024, 2023]);
        years.Where(year => year.IsCurrent).ShouldHaveSingleItem().Year.ShouldBe(2026);
    }

    [Theory(DisplayName = "HandleAsync should offer next year from 1 November Eastern")]
    [InlineData("2026-11-01T03:59:00Z", 2026, TestDisplayName = "31 October Eastern")]
    [InlineData("2026-11-01T04:00:00Z", 2027, TestDisplayName = "1 November Eastern")]
    public async Task HandleAsync_ShouldOfferNextYearFromNovember(string nowUtc, int newest)
    {
        // Arrange

        // Act
        var years = await ListAsync(nowUtc);

        // Assert
        years.First().Year.ShouldBe(newest);
        years.Where(year => year.IsCurrent).ShouldHaveSingleItem().Year.ShouldBe(2026);
    }

    [Fact(DisplayName = "HandleAsync should list only the current year when there are no memberships")]
    public async Task HandleAsync_ShouldListCurrentYear_WhenNoMemberships()
    {
        // Arrange

        // Act
        var years = await ListAsync("2026-06-15T12:00:00Z");

        // Assert
        years.ShouldHaveSingleItem().Year.ShouldBe(2026);
    }

    [Fact(DisplayName = "HandleAsync should mark the years whose season has statistics")]
    public async Task HandleAsync_ShouldMarkYearsWithStatistics()
    {
        // Arrange
        var bowler = BowlerFactory.Create().WithMembership(MembershipType.New, new DateOnly(2020, 3, 1));
        var combined = SeasonFactory.Create(startDate: new DateOnly(2020, 1, 1), endDate: new DateOnly(2021, 12, 31));
        var empty = SeasonFactory.Create(
            description: "2025 Season", startDate: new DateOnly(2025, 1, 1), endDate: new DateOnly(2025, 12, 31));

        await using (var db = fixture.CreateDbContext())
        {
            db.Bowlers.Add(bowler);
            db.Seasons.AddRange(combined, empty);
            db.BowlerSeasonStats.Add(BowlerSeasonStatsFactory.Create(seasonId: combined.Id, bowlerId: bowler.Id));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Act
        var years = await ListAsync("2026-06-15T12:00:00Z");

        // Assert
        years.Where(year => year.HasSeasonStatistics).Select(year => year.Year).ShouldBe([2021, 2020]);
    }
}
