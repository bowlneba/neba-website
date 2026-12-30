using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Legacy.Tournaments;

[IntegrationTest]
[Component("Legacy")]
public sealed class LegacyPlacementPlaySourceTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private const int LegacyTournamentId = 700;

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly FakeLogger<LegacyPlacementPlaySource> _logger = new();

    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it with the class.")]
    private LegacySqlServerDatabase _legacy = null!;
    private int _nextStatsId = 1;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _legacy = await legacyFixture.GetOrCreateDatabaseAsync(nameof(LegacyPlacementPlaySourceTests), CreateSchemaAsync);
        await _legacy.ResetAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private static async Task CreateSchemaAsync(SqlConnection connection)
    {
        await using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE Tournaments (Id int PRIMARY KEY);
            CREATE TABLE Stats (Id int PRIMARY KEY, BowlerId int NOT NULL, TournamentId int NOT NULL);
            CREATE TABLE Stats_MatchPlayStats (Id int PRIMARY KEY, Round int NOT NULL, Score int NULL, Winner bit NOT NULL);
            CREATE TABLE Stats_QualifyingStats (Id int PRIMARY KEY, Score int NOT NULL, Games int NOT NULL, HighGame int NOT NULL);
            """;
        await create.ExecuteNonQueryAsync();
    }

    private async Task ExecuteAsync(string sql, params (string Name, object? Value)[] parameters)
    {
        await using var command = _legacy.Connection.CreateCommand();
#pragma warning disable CA2100 // Test SQL is literal; values are parameters.
        command.CommandText = sql;
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private Task AddLegacyTournamentAsync()
        => ExecuteAsync("INSERT INTO Tournaments (Id) VALUES (@Id)", ("@Id", LegacyTournamentId));

    private async Task<int> AddStatsAsync(int legacyBowlerId, int tournamentId = LegacyTournamentId)
    {
        var id = _nextStatsId++;
        await ExecuteAsync(
            "INSERT INTO Stats (Id, BowlerId, TournamentId) VALUES (@Id, @Bowler, @Tournament)",
            ("@Id", id), ("@Bowler", legacyBowlerId), ("@Tournament", tournamentId));

        return id;
    }

    private async Task AddMatchAsync(int legacyBowlerId, int round, int? score, bool winner, int tournamentId = LegacyTournamentId)
        => await ExecuteAsync(
            "INSERT INTO Stats_MatchPlayStats (Id, Round, Score, Winner) VALUES (@Id, @Round, @Score, @Winner)",
            ("@Id", await AddStatsAsync(legacyBowlerId, tournamentId)), ("@Round", round), ("@Score", score), ("@Winner", winner));

    private async Task AddBlockAsync(int legacyBowlerId, int score, int games, int highGame)
        => await ExecuteAsync(
            "INSERT INTO Stats_QualifyingStats (Id, Score, Games, HighGame) VALUES (@Id, @Score, @Games, @HighGame)",
            ("@Id", await AddStatsAsync(legacyBowlerId)), ("@Score", score), ("@Games", games), ("@HighGame", highGame));

    private async Task<Tournament> AddTournamentAsync(int? legacyId = LegacyTournamentId)
    {
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(legacyId: legacyId, seasonId: season.Id);
        _dbContext.Add(season);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task<Bowler> AddBowlerAsync(int? legacyId, string lastName)
    {
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Pat", lastName: lastName), legacyId: legacyId);
        _dbContext.Add(bowler);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    private Task<PlacementPlay> ReadAsync(TournamentId tournamentId, params BowlerId[] field)
        => new LegacyPlacementPlaySource(_dbContext, _legacy.Connection, _logger)
            .ReadAsync(tournamentId, field, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "ReadAsync should take each bowler's furthest lost match, and give the champion the last score")]
    public async Task ReadAsync_ShouldReturnEliminations()
    {
        // Arrange
        await AddLegacyTournamentAsync();
        var tournament = await AddTournamentAsync();
        var champion = await AddBowlerAsync(1, "Champion");
        var loser = await AddBowlerAsync(2, "Loser");
        await AddMatchAsync(1, 4, 210, winner: true);
        await AddMatchAsync(1, 2, 245, winner: true);
        await AddMatchAsync(2, 4, 190, winner: true);
        await AddMatchAsync(2, 2, 201, winner: false);
        await AddMatchAsync(2, 8, 150, winner: false); // an earlier loss does not count
        await AddMatchAsync(2, 2, 300, winner: false, tournamentId: 999);

        // Act
        var play = await ReadAsync(tournament.Id);

        // Assert
        play.Problem.ShouldBeNull();
        play.MatchPlay[champion.Id].ShouldBe(new MatchPlayFinish(MatchPlayFinish.ChampionRound, 245));
        play.MatchPlay[loser.Id].ShouldBe(new MatchPlayFinish(2, 201));
    }

    [Fact(DisplayName = "ReadAsync should read a play-in round of any size")]
    public async Task ReadAsync_ShouldReturnEliminations_WhenThePlayInRoundIsAnOddSize()
    {
        // Arrange
        await AddLegacyTournamentAsync();
        var tournament = await AddTournamentAsync();
        var playInLoser = await AddBowlerAsync(1, "Playin");
        await AddMatchAsync(1, 35, 180, winner: false);

        // Act
        var play = await ReadAsync(tournament.Id);

        // Assert
        play.Problem.ShouldBeNull();
        play.MatchPlay[playInLoser.Id].ShouldBe(new MatchPlayFinish(35, 180));
    }

    [Fact(DisplayName = "ReadAsync should accept a match with no score")]
    public async Task ReadAsync_ShouldReturnNullScore_WhenNoneRecorded()
    {
        // Arrange
        await AddLegacyTournamentAsync();
        var tournament = await AddTournamentAsync();
        var bowler = await AddBowlerAsync(1, "Baker");
        await AddMatchAsync(1, 8, null, winner: false);

        // Act
        var play = await ReadAsync(tournament.Id);

        // Assert
        play.MatchPlay[bowler.Id].ShouldBe(new MatchPlayFinish(8, null));
    }

    [Fact(DisplayName = "ReadAsync should return each bowler's highest block with its high game, skipping blocks with no games")]
    public async Task ReadAsync_ShouldReturnHighestBlocks()
    {
        // Arrange
        await AddLegacyTournamentAsync();
        var tournament = await AddTournamentAsync();
        var bowler = await AddBowlerAsync(1, "Qualifier");
        var absent = await AddBowlerAsync(2, "Absent");
        await AddBlockAsync(1, 1000, 5, 220);
        await AddBlockAsync(1, 1100, 5, 240);
        await AddBlockAsync(1, 1100, 5, 260);
        await AddBlockAsync(2, 0, 0, 0);

        // Act
        var play = await ReadAsync(tournament.Id);

        // Assert
        play.Blocks[bowler.Id].ShouldBe(new QualifyingBlock(1100, 260));
        play.Blocks.ShouldNotContainKey(absent.Id);
    }

    [Fact(DisplayName = "ReadAsync should report no match play, not a problem, for a known tournament with no rows")]
    public async Task ReadAsync_ShouldReturnEmpty_WhenNoMatchPlay()
    {
        // Arrange
        await AddLegacyTournamentAsync();
        var tournament = await AddTournamentAsync();

        // Act
        var play = await ReadAsync(tournament.Id);

        // Assert
        play.Problem.ShouldBeNull();
        play.MatchPlay.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ReadAsync should report a problem for a tournament with no legacy id")]
    public async Task ReadAsync_ShouldReportProblem_WhenTournamentNotLinked()
    {
        // Arrange
        var tournament = await AddTournamentAsync(legacyId: null);

        // Act
        var play = await ReadAsync(tournament.Id);

        // Assert
        play.Problem.ShouldBe("The tournament is not linked to the Software.");
    }

    [Fact(DisplayName = "ReadAsync should report a problem when the Software has no such tournament")]
    public async Task ReadAsync_ShouldReportProblem_WhenTournamentMissingInSoftware()
    {
        // Arrange
        var tournament = await AddTournamentAsync();

        // Act
        var play = await ReadAsync(tournament.Id);

        // Assert
        play.Problem.ShouldBe("The tournament was not found in the Software.");
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    [Theory(DisplayName = "ReadAsync should report a problem for a finals format whose rounds do not count down")]
    [InlineData(101, TestDisplayName = "Masters winners bracket")]
    [InlineData(-101, TestDisplayName = "Masters losers bracket")]
    [InlineData(999, TestDisplayName = "round robin")]
    public async Task ReadAsync_ShouldReportProblem_WhenFormatUnsupported(int round)
    {
        // Arrange
        await AddLegacyTournamentAsync();
        var tournament = await AddTournamentAsync();
        await AddMatchAsync(1, round, 200, winner: false);

        // Act
        var play = await ReadAsync(tournament.Id);

        // Assert
        play.Problem.ShouldBe($"Its finals format is not supported (round {round.ToString(CultureInfo.InvariantCulture)}).");
    }

    [Fact(DisplayName = "ReadAsync should name unlinked field bowlers when a match play row matches no website bowler")]
    public async Task ReadAsync_ShouldReportProblem_WhenUnmatchedRowAndUnlinkedFieldBowler()
    {
        // Arrange
        await AddLegacyTournamentAsync();
        var tournament = await AddTournamentAsync();
        var unlinked = await AddBowlerAsync(null, "Unlinked");
        await AddMatchAsync(55, 8, 200, winner: false);

        // Act
        var play = await ReadAsync(tournament.Id, unlinked.Id);

        // Assert
        play.Problem.ShouldBe("Not linked to the Software: Pat Unlinked.");
    }

    [Fact(DisplayName = "ReadAsync should ignore an unmatched row when every field bowler is linked")]
    public async Task ReadAsync_ShouldIgnoreUnmatchedRow_WhenFieldLinked()
    {
        // Arrange
        await AddLegacyTournamentAsync();
        var tournament = await AddTournamentAsync();
        var linked = await AddBowlerAsync(1, "Linked");
        await AddMatchAsync(55, 8, 200, winner: false);

        // Act
        var play = await ReadAsync(tournament.Id, linked.Id);

        // Assert
        play.Problem.ShouldBeNull();
        play.MatchPlay.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ReadAsync should report a problem and log the exception when the Software cannot be reached")]
    public async Task ReadAsync_ShouldReportProblem_WhenDatabaseUnreachable()
    {
        // Arrange
        var tournament = await AddTournamentAsync();
        await using var unconfigured = new SqlConnection();

        // Act
        var play = await new LegacyPlacementPlaySource(_dbContext, unconfigured, _logger)
            .ReadAsync(tournament.Id, [], TestContext.Current.CancellationToken);

        // Assert
        play.Problem.ShouldBe("The Software's database could not be read. Try again later.");
        var logged = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        logged.Level.ShouldBe(LogLevel.Error);
        logged.Exception.ShouldNotBeNull();
    }
}