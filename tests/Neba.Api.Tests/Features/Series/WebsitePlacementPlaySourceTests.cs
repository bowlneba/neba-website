using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Series;

[IntegrationTest]
[Component("Series")]
public sealed class WebsitePlacementPlaySourceTests(AppDbContextFixture fixture)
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

    private async Task<IReadOnlyList<BowlerId>> AddBowlersAsync(int count)
    {
        var bowlers = Enumerable.Range(0, count).Select(_ => BowlerFactory.Create()).ToList();
        await _dbContext.Bowlers.AddRangeAsync(bowlers, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return [.. bowlers.Select(b => b.Id)];
    }

    // One squad; each bowler with a block bowls two games. Matches are (round, winner, winning score, loser, losing score).
    private async Task<Tournament> AddTournamentAsync(
        IReadOnlyList<BowlerId> finalists,
        IReadOnlyList<(int Round, int Winner, int Loser)> matches,
        IReadOnlyList<BowlerId>? withBlocks = null,
        MatchBracketSide? side = null,
        bool forfeit = false)
    {
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(startDate: Day, endDate: Day, seasonId: season.Id);
        tournament.AddSquad(new DateTimeOffset(Day, new TimeOnly(15, 0), TimeSpan.Zero)).IsError.ShouldBeFalse();

        foreach (var finalist in finalists)
        {
            tournament.PutFinalist(MatchPlayDefinitionFactory.Finalist(finalist)).IsError.ShouldBeFalse();
        }

        short number = 1;
        foreach (var (round, winner, loser) in matches)
        {
            var winning = MatchPlayDefinitionFactory.Competitor(
                finalists[winner], won: true, scores: [new(1, finalists[winner], 200 + round)]);
            var losing = MatchPlayDefinitionFactory.Competitor(
                finalists[loser], forfeited: forfeit, scores: forfeit ? [] : [new(1, finalists[loser], 150 + round)]);
            var match = tournament.AddMatch(MatchPlayDefinitionFactory.Match(
                side: side, round: (short)round, matchNumber: number++, competitors: [winning, losing]));
            match.IsError.ShouldBeFalse();
            tournament.AddMatchCompetitor(match.Value, winning).IsError.ShouldBeFalse();
            tournament.AddMatchCompetitor(match.Value, losing).IsError.ShouldBeFalse();
        }

        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.Tournaments.AddAsync(tournament, ct);

        var squadId = tournament.Squads.Single().Id;
        foreach (var bowler in withBlocks ?? finalists)
        {
            await _dbContext.SquadScores.AddAsync(SquadScoreFactory.Create(squadId, bowler, 1, 210), ct);
            await _dbContext.SquadScores.AddAsync(SquadScoreFactory.Create(squadId, bowler, 2, 190), ct);
        }

        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return tournament;
    }

    private Task<PlacementPlay> ReadAsync(Tournament tournament)
        => new WebsitePlacementPlaySource(_dbContext)
            .ReadAsync(tournament.Id, [], TestContext.Current.CancellationToken);

    [Fact(DisplayName = "ReadAsync should give each bowler's round out, the champion's last score and their blocks")]
    public async Task ReadAsync_ShouldReturnFinishesAndBlocks()
    {
        // Arrange
        var bowlers = await AddBowlersAsync(4);
        var tournament = await AddTournamentAsync(bowlers, [(4, 0, 2), (4, 1, 3), (2, 0, 1)]);

        // Act
        var play = await ReadAsync(tournament);

        // Assert
        play.Problem.ShouldBeNull();
        play.MatchPlay[bowlers[0]].ShouldBe(new MatchPlayFinish(MatchPlayFinish.ChampionRound, 202));
        play.MatchPlay[bowlers[1]].ShouldBe(new MatchPlayFinish(2, 152));
        play.MatchPlay[bowlers[2]].ShouldBe(new MatchPlayFinish(4, 154));
        play.Blocks[bowlers[0]].ShouldBe(new QualifyingBlock(400, 210));
    }

    [Fact(DisplayName = "ReadAsync should report a problem when no match play has reached the website")]
    public async Task ReadAsync_ShouldReportProblem_WhenThereAreNoMatches()
    {
        // Arrange
        var bowlers = await AddBowlersAsync(2);
        var tournament = await AddTournamentAsync(bowlers, []);

        // Act
        var play = await ReadAsync(tournament);

        // Assert
        play.Problem.ShouldNotBeNull().ShouldContain("has not reached");
    }

    [Fact(DisplayName = "ReadAsync should read a field with a play-in of any size")]
    public async Task ReadAsync_ShouldReturnFinishes_WhenThePlayInRoundIsAnOddSize()
    {
        // Arrange - a field of 3: seeds 2 and 3 bowl the play-in.
        var bowlers = await AddBowlersAsync(3);
        var tournament = await AddTournamentAsync(bowlers, [(3, 1, 2), (2, 0, 1)]);

        // Act
        var play = await ReadAsync(tournament);

        // Assert
        play.Problem.ShouldBeNull();
        play.MatchPlay[bowlers[1]].Round.ShouldBe(2);
        play.MatchPlay[bowlers[2]].Round.ShouldBe(3);
    }

    [Theory(DisplayName = "ReadAsync should report a problem for a finals format it cannot read")]
    [InlineData(1, false, TestDisplayName = "A round that is not a count of bowlers")]
    [InlineData(2, true, TestDisplayName = "Double elimination")]
    public async Task ReadAsync_ShouldReportProblem_WhenFormatIsNotSupported(int round, bool doubleElimination)
    {
        // Arrange
        var bowlers = await AddBowlersAsync(2);
        var tournament = await AddTournamentAsync(
            bowlers, [(round, 0, 1)], side: doubleElimination ? MatchBracketSide.Winners : null);

        // Act
        var play = await ReadAsync(tournament);

        // Assert
        play.Problem.ShouldNotBeNull().ShouldContain("not supported");
    }

    [Fact(DisplayName = "ReadAsync should report a problem when the final is missing")]
    public async Task ReadAsync_ShouldReportProblem_WhenFinalIsMissing()
    {
        // Arrange
        var bowlers = await AddBowlersAsync(4);
        var tournament = await AddTournamentAsync(bowlers, [(4, 0, 2), (4, 1, 3)]);

        // Act
        var play = await ReadAsync(tournament);

        // Assert
        play.Problem.ShouldNotBeNull().ShouldContain("not finished");
    }

    [Fact(DisplayName = "ReadAsync should report a problem when a finalist has no squad scores")]
    public async Task ReadAsync_ShouldReportProblem_WhenSquadScoresAreMissing()
    {
        // Arrange
        var bowlers = await AddBowlersAsync(2);
        var tournament = await AddTournamentAsync(bowlers, [(2, 0, 1)], withBlocks: [bowlers[0]]);

        // Act
        var play = await ReadAsync(tournament);

        // Assert
        play.Problem.ShouldNotBeNull().ShouldContain("Squad scores");
    }

    [Fact(DisplayName = "ReadAsync should give no score to a bowler who forfeited")]
    public async Task ReadAsync_ShouldReturnNoScore_WhenForfeited()
    {
        // Arrange
        var bowlers = await AddBowlersAsync(2);
        var tournament = await AddTournamentAsync(bowlers, [(2, 0, 1)], forfeit: true);

        // Act
        var play = await ReadAsync(tournament);

        // Assert
        play.Problem.ShouldBeNull();
        play.MatchPlay[bowlers[1]].ShouldBe(new MatchPlayFinish(2, null));
    }

    [Fact(DisplayName = "ReadAsync should take each bowler's best block, the high game breaking a tie")]
    public async Task ReadAsync_ShouldReturnBestBlock_AcrossSquads()
    {
        // Arrange - the first squad totals 400 with a 210; the second also totals 400, with a 220.
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await AddBowlersAsync(2);
        var tournament = await AddTournamentAsync(bowlers, [(2, 0, 1)]);
        var tracked = await _dbContext.Tournaments.Include(t => t.Squads).SingleAsync(t => t.Id == tournament.Id, ct);
        var squad = tracked.AddSquad(new DateTimeOffset(Day, new TimeOnly(19, 0), TimeSpan.Zero));
        squad.IsError.ShouldBeFalse();
        await _dbContext.SaveChangesAsync(ct);
        var squadId = tracked.Squads.Single(s => s.Id != tournament.Squads.Single().Id).Id;
        await _dbContext.SquadScores.AddAsync(SquadScoreFactory.Create(squadId, bowlers[0], 1, 220), ct);
        await _dbContext.SquadScores.AddAsync(SquadScoreFactory.Create(squadId, bowlers[0], 2, 180), ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        // Act
        var play = await ReadAsync(tournament);

        // Assert
        play.Blocks[bowlers[0]].ShouldBe(new QualifyingBlock(400, 220));
    }
}