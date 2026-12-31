using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentLineageTests
{
    private static readonly DateTimeOffset Now = LineageFiguresFactory.ValidMadeAtUtc;

    private static LineageGames Games(
        int? squadGames = 100, int? finals = 14, LineageSource squadSource = LineageSource.Bowled,
        LineageSource finalsSource = LineageSource.Bowled)
        => LineageGamesFactory.Create(
            squads:
            [
                LineageGamesFactory.Squad(
                    squadId: SquadId.New(), startsAtUtc: Now, entries: 20, gamesNotFinished: 0, games: squadGames,
                    source: squadSource)
            ],
            finalsGames: finals, finalsSource: finalsSource, finalistCount: null);

    [Fact(DisplayName = "Create should give a $50 donation and no rate")]
    public void Create_ShouldDefaultDonation()
    {
        // Arrange
        var tournamentId = TournamentId.New();

        // Act
        var lineage = TournamentLineage.Create(tournamentId);

        // Assert
        lineage.TournamentId.ShouldBe(tournamentId);
        lineage.TrophyDonation.ShouldBe(50m);
        lineage.LineageRate.ShouldBeNull();
        lineage.Official.ShouldBeNull();
    }

    [Theory(DisplayName = "SetAmounts should refuse an amount out of range")]
    [InlineData(0, 50, 10, "TournamentLineage.RateOutOfRange")]
    [InlineData(100, 50, 10, "TournamentLineage.RateOutOfRange")]
    [InlineData(3, -0.01, 10, "TournamentLineage.DonationOutOfRange")]
    [InlineData(3, 10000, 10, "TournamentLineage.DonationOutOfRange")]
    [InlineData(3, 50, -1, "TournamentLineage.FinalsGamesOutOfRange")]
    [InlineData(3, 50, 1000, "TournamentLineage.FinalsGamesOutOfRange")]
    public void SetAmounts_ShouldRefuse_WhenOutOfRange(decimal rate, decimal donation, int finals, string code)
    {
        // Arrange
        var lineage = TournamentLineageFactory.Create();

        // Act
        var result = lineage.SetAmounts(rate, donation, finals, canTypeFinalsGames: true);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe(code);
        lineage.LineageRate.ShouldBeNull();
    }

    [Fact(DisplayName = "SetAmounts should refuse a new finals number when the games are worked out")]
    public void SetAmounts_ShouldRefuse_WhenFinalsGamesMayNotBeTyped()
    {
        // Arrange
        var lineage = TournamentLineageFactory.Create();

        // Act
        var result = lineage.SetAmounts(3m, 50m, 14, canTypeFinalsGames: false);

        // Assert
        result.FirstError.ShouldBe(TournamentLineageErrors.FinalsGamesNotTyped);
    }

    [Fact(DisplayName = "SetAmounts should take the stored finals number back when typing is no longer allowed")]
    public void SetAmounts_ShouldKeepStoredFinalsGames_WhenSentBack()
    {
        // Arrange
        var lineage = TournamentLineageFactory.CreateWithAmounts(typedFinalsGames: 14);

        // Act
        var result = lineage.SetAmounts(4m, 50m, 14, canTypeFinalsGames: false);

        // Assert
        result.IsError.ShouldBeFalse();
        lineage.LineageRate.ShouldBe(4m);
        lineage.TypedFinalsGames.ShouldBe(14);
    }

    [Fact(DisplayName = "SetAmounts should clear the donation and the finals number")]
    public void SetAmounts_ShouldClear_WhenValuesAreNull()
    {
        // Arrange
        var lineage = TournamentLineageFactory.CreateWithAmounts(typedFinalsGames: 14);

        // Act
        var result = lineage.SetAmounts(3m, null, null, canTypeFinalsGames: false);

        // Assert
        result.IsError.ShouldBeFalse();
        lineage.TrophyDonation.ShouldBeNull();
        lineage.TypedFinalsGames.ShouldBeNull();
    }

    [Theory(DisplayName = "PrepareOfficial should refuse while a figure is missing")]
    [InlineData(false, 100, 14, "TournamentLineage.NoRate")]
    [InlineData(true, null, 14, "TournamentLineage.SquadGamesUnknown")]
    [InlineData(true, 100, null, "TournamentLineage.FinalsGamesUnknown")]
    public void PrepareOfficial_ShouldRefuse_WhenFigureIsMissing(
        bool hasRate, int? squadGames, int? finals, string code)
    {
        // Arrange
        var lineage = TournamentLineageFactory.CreateWithAmounts(rate: hasRate ? 3m : null);

        // Act
        var result = lineage.PrepareOfficial(Games(squadGames, finals), acceptsProjected: true, Now);

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "PrepareOfficial should refuse projected figures nobody accepted")]
    public void PrepareOfficial_ShouldRefuse_WhenProjectedNotAccepted()
    {
        // Arrange
        var lineage = TournamentLineageFactory.CreateWithAmounts();
        var games = Games(finalsSource: LineageSource.Projected);

        // Act
        var result = lineage.PrepareOfficial(games, acceptsProjected: false, Now);

        // Assert
        result.FirstError.ShouldBe(TournamentLineageErrors.ProjectedNotAccepted);
    }

    [Fact(DisplayName = "PrepareOfficial should mark accepted projected figures and record nothing yet")]
    public void PrepareOfficial_ShouldMarkProjection_WhenAccepted()
    {
        // Arrange
        var lineage = TournamentLineageFactory.CreateWithAmounts(rate: 3m);
        var games = Games(squadSource: LineageSource.Projected);

        // Act
        var result = lineage.PrepareOfficial(games, acceptsProjected: true, Now);

        // Assert
        result.Value.IncludesProjection.ShouldBeTrue();
        result.Value.TotalGames.ShouldBe(114);
        result.Value.Lineage.ShouldBe(342m);
        result.Value.AmountOwed.ShouldBe(292m);
        lineage.Official.ShouldBeNull();
    }

    [Fact(DisplayName = "A donation above the lineage should owe $0")]
    public void AmountOwed_ShouldNeverBeNegative()
    {
        // Arrange
        var figures = LineageFiguresFactory.Create(entries: 1, finalsGames: 0, trophyDonation: 500m);

        // Act
        var owed = figures.AmountOwed;

        // Assert
        owed.ShouldBe(0m);
    }

    [Fact(DisplayName = "Stored figures should keep their own rate and donation")]
    public void RecordOfficial_ShouldKeepFigures_WhenAmountsChange()
    {
        // Arrange
        var lineage = TournamentLineageFactory.CreateWithAmounts(rate: 3m);
        var artifactId = TournamentArtifactId.New();
        lineage.RecordOfficial(lineage.PrepareOfficial(Games(), acceptsProjected: false, Now).Value, artifactId);

        // Act
        lineage.SetAmounts(4m, 25m, null, canTypeFinalsGames: false);

        // Assert
        lineage.Official!.Rate.ShouldBe(3m);
        lineage.Official.TrophyDonation.ShouldBe(50m);
        lineage.Official.ArtifactId.ShouldBe(artifactId);
    }
}