using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships;
using Neba.Api.Features.Memberships.ListNonRenewals;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Stats;

namespace Neba.Api.Tests.Features.Memberships.ListNonRenewals;

[IntegrationTest]
[Component("Memberships")]
public sealed class ListNonRenewalsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateOnly LastYear = new(2025, 3, 1);

    private readonly Season _season = SeasonFactory.Create();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private static Bowler Lapsed(string lastName, string firstName = "Pat", bool isDeceased = false)
        => BowlerFactory.Create(name: NameFactory.Create(firstName: firstName, lastName: lastName), isDeceased: isDeceased)
            .WithMembership(MembershipType.New, LastYear);

    private async Task SeedAsync(params (Bowler Bowler, int Tournaments)[] bowlers)
    {
        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(_season);

        foreach (var (bowler, tournaments) in bowlers)
        {
            db.Bowlers.Add(bowler);
            db.BowlerSeasonStats.Add(BowlerSeasonStatsFactory.Create(
                seasonId: _season.Id, bowlerId: bowler.Id, totalTournaments: tournaments, eligibleTournaments: 1));
        }

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<PagedResult<NonRenewalDto>> ListAsync(int page = 1, int pageSize = 25)
    {
        await using var db = fixture.CreateDbContext();
        var handler = new ListNonRenewalsQueryHandler(new MembershipYearReader(db), db);

        return await handler.HandleAsync(
            new ListNonRenewalsQuery { Year = 2026, Page = page, PageSize = pageSize },
            TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "HandleAsync should list a member with 3 or more tournaments, counting every tournament")]
    public async Task HandleAsync_ShouldListByTotalTournaments()
    {
        // Arrange
        await SeedAsync((Lapsed("Three"), 3), (Lapsed("Two"), 2));

        // Act
        var result = await ListAsync();

        // Assert
        var bowler = result.Items.ShouldHaveSingleItem();
        bowler.Name.LastName.ShouldBe("Three");
        bowler.Tournaments.ShouldBe(3);
        result.TotalItems.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync should leave out a bowler who renewed under any yearly type")]
    public async Task HandleAsync_ShouldLeaveOutRenewedBowlers()
    {
        // Arrange
        var renewed = Lapsed("Renewed").WithMembership(MembershipType.Renewal, new DateOnly(2026, 1, 5));
        await SeedAsync((renewed, 5));

        // Act
        var result = await ListAsync();

        // Assert
        result.Items.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should leave out a deceased bowler")]
    public async Task HandleAsync_ShouldLeaveOutDeceasedBowlers()
    {
        // Arrange
        await SeedAsync((Lapsed("Gone", isDeceased: true), 5));

        // Act
        var result = await ListAsync();

        // Assert
        result.Items.ShouldBeEmpty();
        result.TotalItems.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should order by tournaments, then last and first name, and page the result")]
    public async Task HandleAsync_ShouldOrderAndPage()
    {
        // Arrange
        await SeedAsync(
            (Lapsed("Baker", "Zed"), 4),
            (Lapsed("adams"), 4),
            (Lapsed("Baker", "Amy"), 4),
            (Lapsed("Young"), 9));

        // Act
        var first = await ListAsync(page: 1, pageSize: 3);
        var second = await ListAsync(page: 2, pageSize: 3);

        // Assert
        first.Items.Select(item => $"{item.Name.LastName} {item.Name.FirstName}")
            .ShouldBe(["Young Pat", "adams Pat", "Baker Amy"]);
        second.Items.ShouldHaveSingleItem().Name.FirstName.ShouldBe("Zed");
        first.TotalItems.ShouldBe(4);
        second.TotalItems.ShouldBe(4);
    }

    [Fact(DisplayName = "HandleAsync should list nobody when the year before has no statistics")]
    public async Task HandleAsync_ShouldListNobody_WhenNoStatistics()
    {
        // Arrange
        await using (var db = fixture.CreateDbContext())
        {
            db.Seasons.Add(_season);
            db.Bowlers.Add(Lapsed("Nobody"));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Act
        var result = await ListAsync();

        // Assert
        result.Items.ShouldBeEmpty();
        result.TotalItems.ShouldBe(0);
    }
}
