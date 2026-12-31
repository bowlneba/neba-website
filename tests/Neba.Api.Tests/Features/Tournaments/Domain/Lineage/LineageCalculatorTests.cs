using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain.Lineage;

[UnitTest]
[Component("Tournaments")]
public sealed class LineageCalculatorTests
{
    private static readonly DateTimeOffset After = LineageSquadFactsFactory.ValidBowlingDateTimeUtc.AddDays(1);

    private static List<Ulid> Bowlers(int count) => [.. Enumerable.Range(0, count).Select(_ => Ulid.NewUlid())];

    // One score row list for each bowler; every bowler bowls all five games except the ones told otherwise.
    private static List<CompetitorGames> Scored(IEnumerable<Ulid> bowlers, int games = 5)
        => [.. bowlers.Select(id => CompetitorGamesFactory.Create(id, [.. Enumerable.Repeat(200, games)]))];

    [Fact(DisplayName = "A scored squad should bill the games bowled and count the rest as not finished")]
    public void Calculate_ShouldBillScoredGames_WhenSomeAreNotFinished()
    {
        // Arrange
        var bowlers = Bowlers(100);
        List<CompetitorGames> scored = [.. Scored(bowlers.Take(99)), .. Scored(bowlers.Skip(99), games: 3)];
        var facts = LineageFactsFactory.Create(
            squads: [LineageSquadFactsFactory.Create(paidBowlers: bowlers, scored: scored)]);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.Entries.ShouldBe(100);
        games.GamesNotFinished.ShouldBe(2);
        games.QualifyingGames.ShouldBe(498);
        games.Squads[0].Source.ShouldBe(LineageSource.Bowled);
    }

    [Fact(DisplayName = "A squad where nobody has every game should still be projected")]
    public void Calculate_ShouldProject_WhenSquadIsPartlyImported()
    {
        // Arrange
        var bowlers = Bowlers(10);
        var facts = LineageFactsFactory.Create(
            squads: [LineageSquadFactsFactory.Create(paidBowlers: bowlers, scored: Scored(bowlers, games: 2))]);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.QualifyingGames.ShouldBe(50);
        games.GamesNotFinished.ShouldBe(0);
        games.Squads[0].Source.ShouldBe(LineageSource.Projected);
    }

    [Fact(DisplayName = "A scored squad with no games per squad should use the most games anyone bowled")]
    public void Calculate_ShouldUseMostGames_WhenGamesPerSquadIsMissing()
    {
        // Arrange
        var bowlers = Bowlers(2);
        List<CompetitorGames> scored = [.. Scored(bowlers.Take(1), games: 6), .. Scored(bowlers.Skip(1), games: 4)];
        var facts = LineageFactsFactory.Create(
            gamesPerSquad: null, squads: [LineageSquadFactsFactory.Create(scored: scored)]);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.GamesPerSquad.ShouldBe(6);
        games.QualifyingGames.ShouldBe(10);
        games.GamesNotFinished.ShouldBe(2);
    }

    [Fact(DisplayName = "An unscored squad with no games per squad should be unknown")]
    public void Calculate_ShouldBeUnknown_WhenNoGamesPerSquadAndNoScores()
    {
        // Arrange
        var facts = LineageFactsFactory.Create(
            gamesPerSquad: null, squads: [LineageSquadFactsFactory.Create(paidBowlers: Bowlers(4))]);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.QualifyingGames.ShouldBeNull();
        games.TotalGames.ShouldBeNull();
    }

    [Fact(DisplayName = "A squad that started with no entries should be bowled with no games")]
    public void Calculate_ShouldBeBowledWithNothing_WhenPastSquadIsEmpty()
    {
        // Arrange
        var facts = LineageFactsFactory.Create(now: After);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.QualifyingGames.ShouldBe(0);
        games.Squads[0].Source.ShouldBe(LineageSource.Bowled);
    }

    [Theory(DisplayName = "A Baker squad should bill one line for each team, rounded up")]
    [InlineData(30, 6, 36)]
    [InlineData(31, 7, 42)]
    public void Calculate_ShouldBillTeams_WhenBaker(int entries, int teams, int expected)
    {
        // Arrange
        var facts = LineageFactsFactory.Create(
            tournamentType: TournamentType.Baker,
            gamesPerSquad: 6,
            squads: [LineageSquadFactsFactory.Create(paidBowlers: Bowlers(entries))]);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.Entries.ShouldBe(entries);
        games.Teams.ShouldBe(teams);
        games.QualifyingGames.ShouldBe(expected);
    }

    [Fact(DisplayName = "A Baker squad should count as bowled once it starts")]
    public void Calculate_ShouldBeBowled_WhenBakerSquadHasStarted()
    {
        // Arrange
        var facts = LineageFactsFactory.Create(
            tournamentType: TournamentType.Baker,
            squads: [LineageSquadFactsFactory.Create(paidBowlers: Bowlers(5))],
            now: After);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.Squads[0].Source.ShouldBe(LineageSource.Bowled);
    }

    [Theory(DisplayName = "Finals games should be projected from the finalist count")]
    [InlineData("Singles", 32, 62)]
    [InlineData("Eliminator", 40, 78)]
    [InlineData("Tournament of Champions", 32, 124)]
    public void Calculate_ShouldProjectFinals_WhenOnlyFinalistCountIsKnown(string type, int finalists, int expected)
    {
        // Arrange
        var facts = LineageFactsFactory.Create(
            tournamentType: TournamentType.FromName(type),
            finals: LineageFactsFactory.Finals(finalistCount: finalists),
            typedFinalsGames: 5);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.FinalsGames.ShouldBe(expected);
        games.FinalsSource.ShouldBe(LineageSource.Projected);
        games.FinalistCount.ShouldBe(finalists);
        games.CanTypeFinalsGames.ShouldBeFalse();
    }

    [Fact(DisplayName = "Decided match play should win over a typed number")]
    public void Calculate_ShouldUseMatchPlay_WhenDecided()
    {
        // Arrange
        var facts = LineageFactsFactory.Create(
            finals: LineageFactsFactory.Finals(bowledGames: 61, isDecided: true, finalistCount: 32),
            typedFinalsGames: 70);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.FinalsGames.ShouldBe(61);
        games.FinalsSource.ShouldBe(LineageSource.Bowled);
        games.FinalistCount.ShouldBeNull();
        games.CanTypeFinalsGames.ShouldBeFalse();
    }

    [Theory(DisplayName = "A typed number should count when the finals cannot be worked out")]
    [InlineData("Doubles", "Scheduled", null, false, false)]
    [InlineData("Singles", "Completed", 32, false, false)]
    [InlineData("Singles", "Scheduled", 32, true, true)]
    public void Calculate_ShouldUseTypedGames_WhenTypingIsAllowed(
        string type, string status, int? finalists, bool decided, bool missing)
    {
        // Arrange
        var facts = LineageFactsFactory.Create(
            tournamentType: TournamentType.FromName(type),
            status: TournamentStatus.FromName(status),
            finals: LineageFactsFactory.Finals(
                isDecided: decided, isMissingScores: missing, finalistCount: finalists),
            typedFinalsGames: 14);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.FinalsGames.ShouldBe(14);
        games.FinalsSource.ShouldBe(LineageSource.Typed);
        games.CanTypeFinalsGames.ShouldBeTrue();
    }

    [Fact(DisplayName = "Finals games should be unknown with no finalist count and nothing typed")]
    public void Calculate_ShouldBeUnknown_WhenNothingSaysHowManyFinalsGames()
    {
        // Arrange
        var facts = LineageFactsFactory.Create(tournamentType: TournamentType.Masters);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.FinalsGames.ShouldBeNull();
        games.FinalsSource.ShouldBe(LineageSource.Unknown);
        games.CanTypeFinalsGames.ShouldBeTrue();
    }

    [Theory(DisplayName = "A truncated event should bill bowled singles finals and take typed team finals")]
    [InlineData("Singles", 12, "Bowled", false)]
    [InlineData("Doubles", 4, "Typed", true)]
    public void Calculate_ShouldBillOnlyWhatWasBowled_WhenTruncated(
        string type, int expected, string source, bool canType)
    {
        // Arrange
        var facts = LineageFactsFactory.Create(
            tournamentType: TournamentType.FromName(type),
            status: TournamentStatus.Truncated,
            finals: LineageFactsFactory.Finals(bowledGames: 12, finalistCount: 32),
            typedFinalsGames: 4);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.FinalsGames.ShouldBe(expected);
        games.FinalsSource.ShouldBe(Enum.Parse<LineageSource>(source));
        games.CanTypeFinalsGames.ShouldBe(canType);
    }

    [Fact(DisplayName = "A truncated event should bill nothing for a squad with no scores when another has them")]
    public void Calculate_ShouldBillNothing_WhenTruncatedSquadDidNotBowl()
    {
        // Arrange
        var bowlers = Bowlers(10);
        var facts = LineageFactsFactory.Create(
            status: TournamentStatus.Truncated,
            squads:
            [
                LineageSquadFactsFactory.Create(paidBowlers: bowlers, scored: Scored(bowlers)),
                LineageSquadFactsFactory.Create(paidBowlers: Bowlers(8))
            ]);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.QualifyingGames.ShouldBe(50);
        games.Entries.ShouldBe(10);
        games.Squads[1].Games.ShouldBe(0);
    }

    [Fact(DisplayName = "A truncated squad stopped partway should bill only the games scored")]
    public void Calculate_ShouldBillScoredGames_WhenTruncatedPartway()
    {
        // Arrange
        var bowlers = Bowlers(10);
        var facts = LineageFactsFactory.Create(
            status: TournamentStatus.Truncated,
            squads: [LineageSquadFactsFactory.Create(paidBowlers: bowlers, scored: Scored(bowlers, games: 3))]);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.QualifyingGames.ShouldBe(30);
        games.GamesNotFinished.ShouldBe(20);
        games.Squads[0].Source.ShouldBe(LineageSource.Bowled);
    }

    [Fact(DisplayName = "A truncated event with no scores at all should stay projected")]
    public void Calculate_ShouldProject_WhenTruncatedWithNoScores()
    {
        // Arrange
        var facts = LineageFactsFactory.Create(
            status: TournamentStatus.Truncated,
            squads: [LineageSquadFactsFactory.Create(paidBowlers: Bowlers(8))]);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.QualifyingGames.ShouldBe(40);
        games.Squads[0].Source.ShouldBe(LineageSource.Projected);
    }

    [Fact(DisplayName = "A truncated event with no finals on the website should project nothing and allow typing 0")]
    public void Calculate_ShouldAllowTypingZero_WhenTruncatedWithNoFinals()
    {
        // Arrange
        var finals = LineageFactsFactory.Finals(finalistCount: 32);
        var untyped = LineageFactsFactory.Create(status: TournamentStatus.Truncated, finals: finals);
        var typed = untyped with { TypedFinalsGames = 0 };

        // Act
        var before = LineageCalculator.Calculate(untyped);
        var after = LineageCalculator.Calculate(typed);

        // Assert
        before.FinalsGames.ShouldBeNull();
        before.FinalsSource.ShouldBe(LineageSource.Unknown);
        before.CanTypeFinalsGames.ShouldBeTrue();
        after.FinalsGames.ShouldBe(0);
        after.FinalsSource.ShouldBe(LineageSource.Typed);
    }

    [Fact(DisplayName = "A tournament with no squads should not be final")]
    public void Calculate_ShouldNotBeFinal_WhenThereAreNoSquads()
    {
        // Arrange
        var facts = LineageFactsFactory.Create(squads: [], typedFinalsGames: 0, now: After);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.IsFinal.ShouldBeFalse();
        games.GamesPerSquad.ShouldBeNull();
    }

    [Fact(DisplayName = "Every squad bowled and finals in should be final")]
    public void Calculate_ShouldBeFinal_WhenEverythingIsBowled()
    {
        // Arrange
        var bowlers = Bowlers(4);
        var facts = LineageFactsFactory.Create(
            squads: [LineageSquadFactsFactory.Create(paidBowlers: bowlers, scored: Scored(bowlers))],
            finals: LineageFactsFactory.Finals(bowledGames: 6, isDecided: true),
            now: After);

        // Act
        var games = LineageCalculator.Calculate(facts);

        // Assert
        games.IsFinal.ShouldBeTrue();
        games.TotalGames.ShouldBe(26);
    }
}