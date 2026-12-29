using Microsoft.FeatureManagement;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Series;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Series;

[IntegrationTest]
[Component("Series")]
public sealed class FlaggedPlacementPlaySourceTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 3, 7);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    // A two-bowler final the website holds in full: the first bowler wins.
    private async Task<(Tournament Tournament, BowlerId Champion, BowlerId RunnerUp)> AddFinalAsync(bool withMatch = true)
    {
        var ct = TestContext.Current.CancellationToken;
        var champion = BowlerFactory.Create();
        var runnerUp = BowlerFactory.Create();
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id, startDate: Day, endDate: Day);
        tournament.AddSquad(new DateTimeOffset(Day, new TimeOnly(15, 0), TimeSpan.Zero)).IsError.ShouldBeFalse();

        if (withMatch)
        {
            var winning = MatchPlayDefinitionFactory.Competitor(champion.Id, won: true);
            var losing = MatchPlayDefinitionFactory.Competitor(runnerUp.Id);
            tournament.PutFinalist(MatchPlayDefinitionFactory.Finalist(champion.Id)).IsError.ShouldBeFalse();
            tournament.PutFinalist(MatchPlayDefinitionFactory.Finalist(runnerUp.Id)).IsError.ShouldBeFalse();
            var match = tournament.AddMatch(MatchPlayDefinitionFactory.Match(competitors: [winning, losing]));
            match.IsError.ShouldBeFalse();
            tournament.AddMatchCompetitor(match.Value, winning).IsError.ShouldBeFalse();
            tournament.AddMatchCompetitor(match.Value, losing).IsError.ShouldBeFalse();
        }

        await _dbContext.Bowlers.AddRangeAsync([champion, runnerUp], ct);
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        var squadId = tournament.Squads.Single().Id;
        await _dbContext.SquadScores.AddAsync(SquadScoreFactory.Create(squadId, champion.Id), ct);
        await _dbContext.SquadScores.AddAsync(SquadScoreFactory.Create(squadId, runnerUp.Id), ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return (tournament, champion.Id, runnerUp.Id);
    }

    private Task<PlacementPlay> ReadAsync(Tournament tournament, PlacementPlay? software, bool flagOn)
    {
        // Strict: a null software answer means the Software must not be read.
        var softwareSource = new Mock<IPlacementPlaySource>(MockBehavior.Strict);
        if (software is not null)
        {
            softwareSource
                .Setup(s => s.ReadAsync(tournament.Id, It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(software);
        }

        var features = new Mock<IFeatureManager>(MockBehavior.Strict);
        features.Setup(f => f.IsEnabledAsync("StatsFromWebsite_PlacementPlay")).ReturnsAsync(flagOn);

        return new FlaggedPlacementPlaySource(
                softwareSource.Object, new WebsitePlacementPlaySource(_dbContext), features.Object)
            .ReadAsync(tournament.Id, [], TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "ReadAsync should return the Software's answer while the flag is off")]
    public async Task ReadAsync_ShouldReturnSoftwareAnswer_WhenFlagIsOff()
    {
        // Arrange
        var (tournament, _, _) = await AddFinalAsync();
        var software = PlacementPlayFactory.Create(problem: "from the Software");

        // Act
        var play = await ReadAsync(tournament, software, flagOn: false);

        // Assert
        play.ShouldBeSameAs(software);
    }

    [Fact(DisplayName = "ReadAsync should return the website's answer when it holds what the Software shows")]
    public async Task ReadAsync_ShouldReturnWebsiteAnswer_WhenNothingIsShort()
    {
        // Arrange
        var (tournament, champion, _) = await AddFinalAsync();
        var software = PlacementPlayFactory.Create(matchPlay: new Dictionary<BowlerId, MatchPlayFinish>
        {
            [champion] = new(MatchPlayFinish.ChampionRound, 1),
        });

        // Act
        var play = await ReadAsync(tournament, software, flagOn: true);

        // Assert
        play.Problem.ShouldBeNull();
        play.MatchPlay.Count.ShouldBe(2);
    }

    [Theory(DisplayName = "ReadAsync should report a problem when the website is short of the Software")]
    [InlineData("round", TestDisplayName = "A different round out")]
    [InlineData("bowler", TestDisplayName = "A bowler missing from match play")]
    [InlineData("block", TestDisplayName = "A missing qualifying block")]
    public async Task ReadAsync_ShouldReportProblem_WhenWebsiteIsShort(string shortOf)
    {
        // Arrange
        var (tournament, champion, _) = await AddFinalAsync();
        var finishes = new Dictionary<BowlerId, MatchPlayFinish>();
        var blocks = new Dictionary<BowlerId, QualifyingBlock>();
        if (shortOf == "round")
        {
            finishes[champion] = new(4, 190);
        }
        else if (shortOf == "bowler")
        {
            finishes[BowlerId.New()] = new(2, 190);
        }
        else
        {
            blocks[BowlerId.New()] = new(1000, 230);
        }

        // Act
        var play = await ReadAsync(tournament, PlacementPlayFactory.Create(finishes, blocks), flagOn: true);

        // Assert
        play.Problem.ShouldNotBeNull().ShouldContain("do not match");
    }

    [Fact(DisplayName = "ReadAsync should use the website's answer when the Software cannot be read")]
    public async Task ReadAsync_ShouldReturnWebsiteAnswer_WhenSoftwareReadFails()
    {
        // Arrange
        var (tournament, _, _) = await AddFinalAsync();

        // Act
        var play = await ReadAsync(tournament, PlacementPlayFactory.Create(problem: "unreadable"), flagOn: true);

        // Assert
        play.Problem.ShouldBeNull();
        play.MatchPlay.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "ReadAsync should return the website's problem without reading the Software")]
    public async Task ReadAsync_ShouldReturnWebsiteProblem_WhenWebsiteCannotBeRead()
    {
        // Arrange
        var (tournament, _, _) = await AddFinalAsync(withMatch: false);

        // Act
        var play = await ReadAsync(tournament, software: null, flagOn: true);

        // Assert
        play.Problem.ShouldNotBeNull().ShouldContain("has not reached");
    }
}
