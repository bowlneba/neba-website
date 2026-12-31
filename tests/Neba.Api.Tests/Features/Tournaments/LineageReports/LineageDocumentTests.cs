using System.Text;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;
using Neba.Api.Features.Tournaments.LineageReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using QuestPDF.Fluent;

namespace Neba.Api.Tests.Features.Tournaments.LineageReports;

[UnitTest]
[Component("Tournaments")]
public sealed class LineageDocumentTests
{
    private static readonly DateTimeOffset PrintedAt = new(2026, 10, 19, 9, 15, 0, TimeSpan.FromHours(-4));

    private static readonly TournamentReportHeading Heading = new(
        "Sample Open Singles", "Sample Lanes", new DateOnly(2026, 10, 17), new DateOnly(2026, 10, 18), null);

    private static readonly LineageGames Games = LineageGamesFactory.Create(
        squads:
        [
            LineageGamesFactory.Squad(),
            LineageGamesFactory.Squad(
                squadId: SquadId.New(), startsAtUtc: new DateTimeOffset(2026, 10, 18, 14, 0, 0, TimeSpan.Zero),
                entries: 10, gamesNotFinished: 0, games: 50, source: LineageSource.Projected)
        ]);

    private static LineageSheet Sheet(
        decimal? rate = 3.50m, decimal? donation = 50m, bool includeSquads = false, bool isEstimate = true,
        LineageGames? games = null)
        => LineageSheetBuilder.Build(
            Heading, games ?? Games, rate, donation, includeSquads, isEstimate, PrintedAt);

    [Theory(DisplayName = "The statement should make a one page PDF")]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Build_ShouldMakeOnePage(bool includeSquads, bool isEstimate)
    {
        // Arrange
        var sheet = Sheet(includeSquads: includeSquads, isEstimate: isEstimate);

        // Act
        var pages = LineageDocument.Build(sheet).GenerateImages().ToList();

        // Assert
        pages.Count.ShouldBe(1);
        Encoding.ASCII.GetString(LineageDocument.Generate(sheet), 0, 4).ShouldBe("%PDF");
    }

    [Fact(DisplayName = "Lines should work out the money from the games and rate")]
    public void Lines_ShouldWorkOutMoney()
    {
        // Arrange
        var sheet = Sheet();

        // Act
        var lines = LineageDocument.Lines(sheet);

        // Assert
        lines.Select(line => (line.Label, line.Value)).ShouldBe(
        [
            ("Entries", "110"),
            ("Qualifying games per squad", "5"),
            ("Less games not finished", "2"),
            ("Qualifying games", "548"),
            ("Finals games (projected, 32 finalists)", "62"),
            ("Total games", "610"),
            ("Lineage rate", "$3.50"),
            ("Lineage", "$2,135.00"),
            ("Less trophy donation", "$50.00"),
            ("Total to center", "$2,085.00")
        ]);
    }

    [Fact(DisplayName = "Lines should show a dash for money with no rate")]
    public void Lines_ShouldDashMoney_WhenNoRate()
    {
        // Arrange
        var sheet = Sheet(rate: null, donation: null);

        // Act
        var lines = LineageDocument.Lines(sheet);

        // Assert
        lines.Where(line => line.Label is "Lineage rate" or "Lineage" or "Less trophy donation" or "Total to center")
            .ShouldAllBe(line => line.Value == "\u2013");
    }

    [Fact(DisplayName = "An official copy should not say projected")]
    public void Lines_ShouldNotSayProjected_WhenOfficial()
    {
        // Arrange
        var sheet = Sheet(includeSquads: true, isEstimate: false);

        // Act
        var lines = LineageDocument.Lines(sheet);

        // Assert
        lines.Select(line => line.Label).ShouldContain("Finals games (32 finalists)");
        sheet.Squads.ShouldAllBe(squad => !squad.IsProjected);
    }

    [Fact(DisplayName = "A Baker statement should show its teams after entries")]
    public void Lines_ShouldShowTeams_WhenBaker()
    {
        // Arrange
        var baker = Games with { Squads = [Games.Squads[0] with { Teams = 20 }] };

        // Act
        var lines = LineageDocument.Lines(Sheet(games: baker));

        // Assert
        lines[1].ShouldBe(("Teams", "20", false));
    }

    [Fact(DisplayName = "Games by squad should print only when asked, on Eastern time")]
    public void Build_ShouldAddSquads_OnlyWhenAsked()
    {
        // Arrange
        // Act
        var without = Sheet();
        var with = Sheet(includeSquads: true);

        // Assert
        without.Squads.ShouldBeEmpty();
        with.Squads.Count.ShouldBe(2);
        with.Squads[0].StartsAt.Offset.ShouldBe(TimeSpan.FromHours(-4));
        with.Squads[1].IsProjected.ShouldBeTrue();
    }

    [Fact(DisplayName = "Subtitle should give the center and dates")]
    public void Subtitle_ShouldDescribeCenterAndDates()
    {
        // Arrange
        var sheet = Sheet();

        // Act
        var subtitle = LineageDocument.Subtitle(sheet);

        // Assert
        subtitle.ShouldBe("Sample Lanes - October 17 - October 18, 2026 - Lineage Statement");
    }

    [Theory(DisplayName = "A printed copy should take the saved amounts, or the default donation, and say if it is an estimate")]
    [InlineData(true, TestDisplayName = "Saved")]
    [InlineData(false, TestDisplayName = "Nothing saved")]
    public void ForPrint_ShouldUseSavedAmounts(bool isSaved)
    {
        // Arrange
        var saved = isSaved
            ? TournamentLineageFactory.CreateWithAmounts(TournamentId.New(), 4m, 25m)
            : null;

        // Act
        var sheet = LineageSheetBuilder.ForPrint(Heading, Games, saved, includeSquads: false, PrintedAt);

        // Assert
        sheet.Rate.ShouldBe(isSaved ? 4m : null);
        sheet.TrophyDonation.ShouldBe(isSaved ? 25m : 50m);
        sheet.IsEstimate.ShouldBeTrue();
    }
}