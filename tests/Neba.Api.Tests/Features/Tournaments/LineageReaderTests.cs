using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[IntegrationTest]
[Component("Tournaments")]
public sealed class LineageReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Morning = new(2026, 7, 11, 13, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season =
        SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));

    private int _legacyId;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private Tournament NewTournament(
        TournamentType? type = null, TournamentStatus? status = null, decimal? ratio = 2m)
        => TournamentFactory.Create(
            tournamentType: type,
            startDate: DateOnly.FromDateTime(Morning.DateTime),
            endDate: DateOnly.FromDateTime(Morning.DateTime),
            seasonId: _season.Id,
            squads: [SquadFactory.Create(bowlingDateTime: Morning)],
            status: status,
            gamesPerSquad: 2,
            squadCutRatio: ratio,
            finalsRatio: ratio);

    private Bowler NewBowler()
    {
        _legacyId++;
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(lastName: $"Bowler{_legacyId}"), legacyId: _legacyId);
        _dbContext.Add(bowler);

        return bowler;
    }

    private void Enter(Tournament tournament, Bowler bowler, RegistrationStatus status, params int[] scores)
    {
        var squadId = tournament.Squads.Single().Id;
        _dbContext.Add(RegistrationFactory.Create(
            squadId, bowler.Id, status, legacyId: bowler.LegacyId, hasLane: false));
        for (var i = 0; i < scores.Length; i++)
        {
            _dbContext.Add(SquadScoreFactory.Create(squadId, bowler.Id, (short)(i + 1), scores[i]));
        }
    }

    // One match, with a score for each side unless told otherwise.
    private static void Play(
        Tournament tournament, MatchBracketSide? side, short round, short number,
        (Bowler Bowler, bool Won, bool Forfeited, int Games) first,
        (Bowler Bowler, bool Won, bool Forfeited, int Games) second,
        int? tieBreaker = null)
    {
        var match = tournament.AddMatch(new(side, round, number, 1, [])).Value;
        foreach (var (bowler, won, forfeited, games) in new[] { first, second })
        {
            tournament.AddMatchCompetitor(match, new(
                    bowler.Id, won, forfeited, null,
                    [.. Enumerable.Range(1, games).Select(game => new MatchGameScoreDefinition(
                        (short)game, bowler.Id, 200))],
                    tieBreaker))
                .IsError.ShouldBeFalse();
        }
    }

    private static void Seed(Tournament tournament, params Bowler[] bowlers)
    {
        foreach (var bowler in bowlers)
        {
            tournament.PutFinalist(new(bowler.Id, null)).IsError.ShouldBeFalse();
        }
    }

    private async Task<LineageGames> ReadGamesAsync(Tournament tournament)
    {
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var db = fixture.CreateDbContext();
        var result = await new LineageReader(db, new FinalsCutReader(db), TimeProvider.System)
            .ReadAsync(tournament.Id, null, TestContext.Current.CancellationToken);

        return result.Value.Games;
    }

    [Fact(DisplayName = "Paid entries should count and reserved ones should not")]
    public async Task ReadAsync_ShouldCountPaidEntriesOnly()
    {
        // Arrange
        var tournament = NewTournament();
        Enter(tournament, NewBowler(), RegistrationStatus.Paid, 200, 210);
        Enter(tournament, NewBowler(), RegistrationStatus.Paid, 190);
        Enter(tournament, NewBowler(), RegistrationStatus.Reserved);

        // Act
        var games = await ReadGamesAsync(tournament);

        // Assert
        games.Entries.ShouldBe(2);
        games.QualifyingGames.ShouldBe(3);
        games.GamesNotFinished.ShouldBe(1);
    }

    [Fact(DisplayName = "Forfeits and roll-offs should not be billed")]
    public async Task ReadAsync_ShouldNotBillForfeitsOrRollOffs()
    {
        // Arrange
        var tournament = NewTournament();
        var (first, second, third) = (NewBowler(), NewBowler(), NewBowler());
        Seed(tournament, first, second, third);
        Play(tournament, null, 3, 1, (second, true, false, 1), (third, false, true, 0));
        Play(tournament, null, 2, 1, (first, true, false, 1), (second, false, false, 1), tieBreaker: 30);

        // Act
        var games = await ReadGamesAsync(tournament);

        // Assert
        games.FinalsGames.ShouldBe(3);
        games.FinalsSource.ShouldBe(LineageSource.Bowled);
    }

    [Fact(DisplayName = "A full bracket should give the finalist count")]
    public async Task ReadAsync_ShouldCountFinalistsFromBracket()
    {
        // Arrange
        var tournament = NewTournament(ratio: null);
        var field = new[] { NewBowler(), NewBowler(), NewBowler(), NewBowler() };
        Seed(tournament, field);
        Play(tournament, null, 4, 1, (field[0], true, false, 1), (field[1], false, false, 1));

        // Act
        var games = await ReadGamesAsync(tournament);

        // Assert
        games.FinalistCount.ShouldBe(4);
        games.FinalsGames.ShouldBe(6);
        games.FinalsSource.ShouldBe(LineageSource.Projected);
    }

    [Fact(DisplayName = "The cut rules should give the finalist count before match play")]
    public async Task ReadAsync_ShouldCountFinalistsFromCut()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = NewTournament();
        for (var i = 0; i < 12; i++)
        {
            Enter(tournament, NewBowler(), RegistrationStatus.Paid, 200 + i, 200);
        }

        // Act
        var games = await ReadGamesAsync(tournament);

        // Assert
        await using var db = fixture.CreateDbContext();
        var found = await new QualifyingFieldReader(db).ReadTournamentAsync(tournament.Id, ct);
        var cut = (await new FinalsCutReader(db).ReadAsync(found.Value, ct)).Value.Cut;
        cut.FinalistCount.ShouldBeGreaterThan(1);
        games.FinalistCount.ShouldBe(cut.FinalistCount);
        games.FinalsGames.ShouldBe((cut.FinalistCount - 1) * 2);
    }

    [Fact(DisplayName = "The Masters should have no finalist count")]
    public async Task ReadAsync_ShouldGiveNoFinalistCount_ForMasters()
    {
        // Arrange
        var tournament = NewTournament(TournamentType.Masters);
        for (var i = 0; i < 12; i++)
        {
            Enter(tournament, NewBowler(), RegistrationStatus.Paid, 200 + i, 200);
        }

        // Act
        var games = await ReadGamesAsync(tournament);

        // Assert
        games.FinalistCount.ShouldBeNull();
        games.FinalsGames.ShouldBeNull();
    }

    [Theory(DisplayName = "The Masters should wait for the second final when the winners bracket winner loses")]
    [InlineData(true, false, "Bowled", 4, TestDisplayName = "winners bracket winner takes the final")]
    [InlineData(false, false, "Unknown", null, TestDisplayName = "second final still to bowl")]
    [InlineData(false, true, "Bowled", 6, TestDisplayName = "second final bowled")]
    public async Task ReadAsync_ShouldDecideDoubleElimination(
        bool winnersHold, bool secondFinal, string source, int? expected)
    {
        // Arrange
        var tournament = NewTournament(TournamentType.Masters);
        var (first, second) = (NewBowler(), NewBowler());
        Seed(tournament, first, second);
        Play(tournament, MatchBracketSide.Winners, 1, 1, (first, true, false, 1), (second, false, false, 1));
        Play(tournament, MatchBracketSide.Final, 1, 1,
            (first, winnersHold, false, 1), (second, !winnersHold, false, 1));
        if (secondFinal)
        {
            Play(tournament, MatchBracketSide.Losers, 7, 1, (first, true, false, 1), (second, false, false, 1));
        }

        // Act
        var games = await ReadGamesAsync(tournament);

        // Assert
        games.FinalsSource.ShouldBe(Enum.Parse<LineageSource>(source));
        games.FinalsGames.ShouldBe(expected);
    }

    [Fact(DisplayName = "A walkover winner with no score should not count as missing")]
    public async Task ReadAsync_ShouldNotMissWalkoverScores()
    {
        // Arrange
        var tournament = NewTournament();
        var (first, second, third) = (NewBowler(), NewBowler(), NewBowler());
        Seed(tournament, first, second, third);
        Play(tournament, null, 3, 1, (second, true, false, 0), (third, false, true, 0));
        Play(tournament, null, 2, 1, (first, true, false, 1), (second, false, false, 1));

        // Act
        var games = await ReadGamesAsync(tournament);

        // Assert
        games.FinalsSource.ShouldBe(LineageSource.Bowled);
        games.FinalsGames.ShouldBe(2);
    }

    [Fact(DisplayName = "A cancelled tournament should be refused")]
    public async Task ReadAsync_ShouldRefuseCancelled()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = NewTournament(status: TournamentStatus.Cancelled);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await new LineageReader(_dbContext, new FinalsCutReader(_dbContext), TimeProvider.System)
            .ReadAsync(tournament.Id, null, ct);

        // Assert
        result.FirstError.ShouldBe(TournamentLineageErrors.Cancelled);
    }

    [Fact(DisplayName = "An unknown tournament should give not found")]
    public async Task ReadAsync_ShouldGiveNotFound()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await new LineageReader(_dbContext, new FinalsCutReader(_dbContext), TimeProvider.System)
            .ReadAsync(id, null, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Code.ShouldBe(TournamentErrors.TournamentNotFound(id).Code);
    }

    [Fact(DisplayName = "A decided final missing a score should let staff type the finals games")]
    public async Task ReadAsync_ShouldAllowTyping_WhenScoresAreMissing()
    {
        // Arrange
        var tournament = NewTournament();
        var (first, second) = (NewBowler(), NewBowler());
        Seed(tournament, first, second);
        Play(tournament, null, 2, 1, (first, true, false, 1), (second, false, false, 0));

        // Act
        var games = await ReadGamesAsync(tournament);

        // Assert
        games.FinalsSource.ShouldNotBe(LineageSource.Bowled);
        games.CanTypeFinalsGames.ShouldBeTrue();
    }

    [Theory(DisplayName = "There should be no finalist count for a team event, an empty field or a partial bracket")]
    [InlineData("Doubles", false, TestDisplayName = "Team event with no bracket")]
    [InlineData("Singles", false, TestDisplayName = "Cut cannot be worked out with no entries")]
    [InlineData("Singles", true, TestDisplayName = "Bracket larger than the finalist list")]
    public async Task ReadAsync_ShouldGiveNoFinalistCount(string type, bool partialBracket)
    {
        // Arrange
        var tournament = NewTournament(TournamentType.FromName(type));
        if (partialBracket)
        {
            var (first, second) = (NewBowler(), NewBowler());
            Seed(tournament, first, second);
            Play(tournament, null, 4, 1, (first, true, false, 1), (second, false, false, 1));
        }

        // Act
        var games = await ReadGamesAsync(tournament);

        // Assert
        games.FinalistCount.ShouldBeNull();
    }
}