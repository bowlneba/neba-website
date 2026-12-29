using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SquadStandingsReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Morning = new(2025, 10, 4, 13, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly SquadDay = new(2025, 10, 4);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private Season _season = null!;
    private int _legacyId;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _season = SeasonFactory.Create(startDate: new DateOnly(2025, 1, 1), endDate: new DateOnly(2025, 12, 31));
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    [Fact(DisplayName = "An unknown tournament should be not found")]
    public async Task ReadAsync_ShouldReturnNotFound_WhenTournamentDoesNotExist()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await ReadAsync(id);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Theory(DisplayName = "A tournament that shows no squad scores should give no squads")]
    [InlineData("Singles", "Cancelled", TestDisplayName = "Cancelled")]
    [InlineData("Doubles", "Scheduled", TestDisplayName = "team type")]
    [InlineData("Tournament of Champions", "Scheduled", TestDisplayName = "Tournament of Champions")]
    public async Task ReadAsync_ShouldGiveNoSquads_WhenTournamentShowsNone(string type, string status)
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning], TournamentType.FromName(type), TournamentStatus.FromName(status));
        await SeedBowlerAsync(tournament.Squads.Single().Id, [200]);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.ShowsScores.ShouldBeFalse();
        result.Value.Squads.ShouldBeEmpty();
        result.Value.SquadIds.ShouldBe([tournament.Squads.Single().Id]);
    }

    [Fact(DisplayName = "Marks should reach the rows")]
    public async Task ReadAsync_ShouldGiveMarks_WhenBowlersHaveScores()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        var squadId = tournament.Squads.Single().Id;
        await SeedBowlerAsync(squadId, [270, 270, 260], lastName: "High");
        await SeedBowlerAsync(squadId, [150], lastName: "Low");

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.ShowsScores.ShouldBeTrue();
        var squad = result.Value.Squads.Single();
        var high = squad.Finished.Concat(squad.DidNotFinish).Single(row => row.BowlerName == "Al High");
        high.OverUnder.ShouldBe(200);
        high.HighGames.ShouldBe([1, 2, 3]);
        high.BigBlockGames.ShouldBe([1, 2, 3]);
        var low = squad.Finished.Concat(squad.DidNotFinish).Single(row => row.BowlerName == "Al Low");
        low.OverUnder.ShouldBe(-50);
        low.HighGames.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A paid bowler with no scores should be an entry, and a reservation should not")]
    public async Task ReadAsync_ShouldCountPaidAndNotReserved()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        var squadId = tournament.Squads.Single().Id;
        await SeedBowlerAsync(squadId, [200], lastName: "Scored");
        await SeedBowlerAsync(squadId, [], lastName: "Paid", registration: RegistrationStatus.Paid);
        await SeedBowlerAsync(squadId, [], lastName: "Reserved", registration: RegistrationStatus.Reserved);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        var squad = result.Value.Squads.Single();
        squad.Entries.ShouldBe(2);
        squad.Finished.Select(row => row.BowlerName).ShouldBe(["Al Scored"]);
        squad.DidNotFinish.Select(row => row.BowlerName).ShouldBe(["Al Paid"]);
    }

    [Fact(DisplayName = "Full ties and bowlers with no scores should come in name order")]
    public async Task ReadAsync_ShouldOrderByName_WhenNothingElseDiffers()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        var squadId = tournament.Squads.Single().Id;
        await SeedBowlerAsync(squadId, [200], lastName: "Young");
        await SeedBowlerAsync(squadId, [200], lastName: "Adams");
        await SeedBowlerAsync(squadId, [], lastName: "Wood", registration: RegistrationStatus.Paid);
        await SeedBowlerAsync(squadId, [], lastName: "Baker", registration: RegistrationStatus.Paid);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        var squad = result.Value.Squads.Single();
        squad.Finished.Select(row => row.BowlerName).ShouldBe(["Al Adams", "Al Young"]);
        squad.DidNotFinish.Select(row => row.BowlerName).ShouldBe(["Al Baker", "Al Wood"]);
    }

    [Fact(DisplayName = "A game number below 1 should be left out")]
    public async Task ReadAsync_ShouldLeaveOutTheGame_WhenItsNumberIsZero()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        var squadId = tournament.Squads.Single().Id;
        var bowlerId = await SeedBowlerAsync(squadId, [200]);
        _dbContext.Add(SquadScoreFactory.Create(squadId, bowlerId, 0, 150));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().Finished.Single().Games.ShouldBe([200]);
    }

    [Fact(DisplayName = "Squads should come in bowling order, with the cut and each game in its place")]
    public async Task ReadAsync_ShouldReturnSquadsWithCut()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning.AddHours(4), Morning], gamesPerSquad: 3, ratio: 2m);
        var early = tournament.Squads.Single(s => s.BowlingDateTimeUtc == Morning).Id;
        var late = tournament.Squads.Single(s => s.BowlingDateTimeUtc != Morning).Id;
        var repeat = await SeedBowlerAsync(early, [250, 250, 250], lastName: "Repeat");
        await SeedBowlerAsync(early, [100, 100, 100], lastName: "Low");
        await SeedScoresAsync(late, repeat, [200, 200, 200]);
        await SeedBowlerAsync(late, [190, 180], lastName: "Short");

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        var squads = result.Value.Squads.ToList();
        squads.Select(s => s.SquadId).ShouldBe([early, late]);
        squads[0].CutScore.ShouldBe(750);
        squads[0].StartsAt.Offset.ShouldBe(TimeSpan.FromHours(-4));
        var second = squads[1].Finished.Single();
        second.AdvancedInSquadId.ShouldBe(early);
        second.Advances.ShouldBeTrue();
        squads[1].DidNotFinish.Single().Games.ShouldBe([190, 180, null]);
    }

    [Theory(DisplayName = "A bowler should carry the side cut they are in, by priority")]
    [InlineData("Female", 1955, "W", TestDisplayName = "woman of 70 is in Women first")]
    [InlineData("Male", 1955, "SS", TestDisplayName = "man of 70 is Super Senior before Senior")]
    [InlineData("Male", 1970, "SR", TestDisplayName = "man of 55 is Senior")]
    [InlineData("Male", 1990, null, TestDisplayName = "man of 35 is in none")]
    public async Task ReadAsync_ShouldGiveSideCutByPriority(string gender, int birthYear, string? expected)
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        await SeedStandardSideCutsAsync();
        await SeedBowlerAsync(
            tournament.Squads.Single().Id, [200],
            gender: Gender.FromName(gender), dateOfBirth: new DateOnly(birthYear, 1, 1));

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().Finished.Single().SideCutAbbreviation.ShouldBe(expected);
    }

    [Theory(DisplayName = "Age should count on the day the squad bowls")]
    [InlineData(0, "SR", TestDisplayName = "turns 50 that day")]
    [InlineData(1, null, TestDisplayName = "turns 50 the next day")]
    public async Task ReadAsync_ShouldCountAgeOnSquadDate(int daysAfter, string? expected)
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        await SeedStandardSideCutsAsync();
        await SeedBowlerAsync(
            tournament.Squads.Single().Id, [200],
            gender: Gender.Male, dateOfBirth: SquadDay.AddYears(-50).AddDays(daysAfter));

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().Finished.Single().SideCutAbbreviation.ShouldBe(expected);
    }

    [Fact(DisplayName = "A tournament's own side cuts should replace its type's starting set")]
    public async Task ReadAsync_ShouldUseOwnSideCuts_WhenTheTournamentHasThem()
    {
        // Arrange
        var senior = SideCutFactory.Senior();
        var women = SideCutFactory.Women();
        _dbContext.AddRange(senior, women);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var tournament = await SeedTournamentAsync([Morning]);
        ((ICollection<TournamentSideCut>)tournament.SideCuts).Add(TournamentSideCutFactory.Create(senior.Id));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        await SeedBowlerAsync(
            tournament.Squads.Single().Id, [200], gender: Gender.Female, dateOfBirth: new DateOnly(1960, 1, 1));

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        var row = result.Value.Squads.Single().Finished.Single();
        row.SideCutAbbreviation.ShouldBe("SR");
        row.SideCutName.ShouldBe("Senior");
        row.SideCutColor.ShouldBe("#0000FF");
    }

    [Theory(DisplayName = "A tournament with no side cuts should use its type's starting set only before 2026")]
    [InlineData(2025, "SR", TestDisplayName = "2025 uses the starting set")]
    [InlineData(2026, null, TestDisplayName = "2026 has none")]
    public async Task ReadAsync_ShouldUseStartingSideCuts_OnlyBefore2026(int year, string? expected)
    {
        // Arrange
        var startDate = new DateOnly(year, 10, 4);
        var tournament = await SeedTournamentAsync([Morning.AddYears(year - Morning.Year)], startDate: startDate);
        await SeedStandardSideCutsAsync();
        await SeedBowlerAsync(
            tournament.Squads.Single().Id, [200], gender: Gender.Male, dateOfBirth: new DateOnly(1970, 1, 1));

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().Finished.Single().SideCutAbbreviation.ShouldBe(expected);
    }

    private Task<ErrorOr<SquadStandingsReading>> ReadAsync(TournamentId id)
        => new SquadStandingsReader(_dbContext).ReadAsync(id, TestContext.Current.CancellationToken);

    private async Task<Tournament> SeedTournamentAsync(
        IReadOnlyCollection<DateTimeOffset> squadStarts,
        TournamentType? type = null,
        TournamentStatus? status = null,
        short? gamesPerSquad = null,
        decimal? ratio = null,
        DateOnly? startDate = null)
    {
        var tournament = TournamentFactory.Create(
            tournamentType: type,
            startDate: startDate ?? SquadDay,
            endDate: (startDate ?? SquadDay).AddDays(1),
            seasonId: _season.Id,
            squads: [.. squadStarts.Select(start => SquadFactory.Create(bowlingDateTime: start))],
            status: status,
            gamesPerSquad: gamesPerSquad,
            squadCutRatio: ratio);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task SeedStandardSideCutsAsync()
    {
        _dbContext.AddRange(SideCutFactory.StandardNebaSideCuts());
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<BowlerId> SeedBowlerAsync(
        SquadId squadId,
        int[] scores,
        string? lastName = null,
        RegistrationStatus? registration = null,
        Gender? gender = null,
        DateOnly? dateOfBirth = null)
    {
        _legacyId++;
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Al", lastName: lastName),
            legacyId: _legacyId,
            gender: gender,
            dateOfBirth: dateOfBirth);
        _dbContext.Add(bowler);

        if (registration is not null)
        {
            _dbContext.Add(RegistrationFactory.Create(squadId, bowler.Id, registration, legacyId: _legacyId, hasLane: false));
        }

        await SeedScoresAsync(squadId, bowler.Id, scores);

        return bowler.Id;
    }

    private async Task SeedScoresAsync(SquadId squadId, BowlerId bowlerId, int[] scores)
    {
        _dbContext.AddRange(scores.Select((score, index) =>
            SquadScoreFactory.Create(squadId, bowlerId, (short)(index + 1), score)));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}