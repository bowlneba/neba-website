using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships;
using Neba.Api.Features.Memberships.GetFirstSeasonCounts;
using Neba.Api.Features.Seasons.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Stats;

namespace Neba.Api.Tests.Features.Memberships.GetFirstSeasonCounts;

[IntegrationTest]
[Component("Memberships")]
public sealed class GetFirstSeasonCountsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Season _season = SeasonFactory.Create();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private static Bowler Member(MembershipType type, bool isDeceased = false)
        => BowlerFactory.Create(isDeceased: isDeceased).WithMembership(type, new DateOnly(2025, 3, 1));

    private async Task SeedAsync(params (Bowler Bowler, int? Tournaments)[] bowlers)
    {
        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(_season);

        foreach (var (bowler, tournaments) in bowlers)
        {
            db.Bowlers.Add(bowler);

            if (tournaments is { } count)
            {
                db.BowlerSeasonStats.Add(BowlerSeasonStatsFactory.Create(
                    seasonId: _season.Id, bowlerId: bowler.Id, totalTournaments: count, eligibleTournaments: 1));
            }
        }

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<FirstSeasonCountsDto> CountAsync()
    {
        await using var db = fixture.CreateDbContext();
        var handler = new GetFirstSeasonCountsQueryHandler(new MembershipYearReader(db));

        return await handler.HandleAsync(
            new GetFirstSeasonCountsQuery { Year = 2025 }, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "HandleAsync should count New members and those with 2 or more tournaments")]
    public async Task HandleAsync_ShouldCountNewMembers()
    {
        // Arrange
        await SeedAsync(
            (Member(MembershipType.New), 2),
            (Member(MembershipType.New), 1),
            (Member(MembershipType.New), null),
            (Member(MembershipType.Renewal), 5));

        // Act
        var counts = await CountAsync();

        // Assert
        counts.NewMembers.ShouldBe(3);
        counts.BowledTwoOrMore.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync should still count a deceased new member")]
    public async Task HandleAsync_ShouldCountDeceasedMembers()
    {
        // Arrange
        await SeedAsync((Member(MembershipType.New, isDeceased: true), 4));

        // Act
        var counts = await CountAsync();

        // Assert
        counts.NewMembers.ShouldBe(1);
        counts.BowledTwoOrMore.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync should have no returning count when the season has no statistics")]
    public async Task HandleAsync_ShouldBeNull_WhenNoStatistics()
    {
        // Arrange
        await SeedAsync((Member(MembershipType.New), null));

        // Act
        var counts = await CountAsync();

        // Assert
        counts.NewMembers.ShouldBe(1);
        counts.BowledTwoOrMore.ShouldBeNull();
    }
}
