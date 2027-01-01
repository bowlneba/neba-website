using System.Text;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrizeListReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using QuestPDF.Fluent;

namespace Neba.Api.Tests.Features.Tournaments.PrizeListReports;

[UnitTest]
[Component("Tournaments")]
public sealed class PrizeListDocumentTests
{
    private static readonly DateTimeOffset PrintedAt = new(2026, 10, 19, 9, 15, 0, TimeSpan.FromHours(-4));

    private static readonly TournamentReportHeading Heading = new(
        "Sample Open Singles", "Sample Lanes", new DateOnly(2026, 10, 17), new DateOnly(2026, 10, 18), null);

    [Theory(DisplayName = "Each copy of a short list should fit one page")]
    [InlineData("Public", TestDisplayName = "Public")]
    [InlineData("Usbc", TestDisplayName = "USBC")]
    public void Build_ShouldMakeOnePage(string copy)
    {
        // Arrange
        var content = PrizeListContent.From(PrizeListModelFactory.Create(), PrizeListCopy.FromName(copy));

        // Act
        var pages = PrizeListDocument.Build(Heading, PrintedAt, content).GenerateImages().ToList();

        // Assert
        pages.Count.ShouldBe(1);
        Encoding.ASCII.GetString(PrizeListDocument.Generate(Heading, PrintedAt, content), 0, 4).ShouldBe("%PDF");
    }

    [Theory(DisplayName = "A copy with side prize fund winners should lay out on one page")]
    [InlineData("Public", TestDisplayName = "Public")]
    [InlineData("Usbc", TestDisplayName = "USBC")]
    public void Build_ShouldLayOutFunds(string copy)
    {
        // Arrange
        var model = PrizeListModelFactory.Create(funds:
        [
            PrizeListFundFactory.Create(winners:
            [
                PrizeListFundRowFactory.Create(place: 1, amount: 600m, isScholarship: true),
                PrizeListFundRowFactory.Create(place: 2, name: "Sam Lee", legalName: "Samuel Lee", amount: 400m)
            ])
        ]);
        var content = PrizeListContent.From(model, PrizeListCopy.FromName(copy));

        // Act
        var pages = PrizeListDocument.Build(Heading, PrintedAt, content).GenerateImages().ToList();

        // Assert
        pages.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A long list should run to more pages")]
    public void Build_ShouldPageLongList()
    {
        // Arrange
        var model = PrizeListModelFactory.Create(
            places: [.. Enumerable.Range(1, 90).Select(place => PrizeListPlaceRowFactory.Create(place))]);
        var content = PrizeListContent.From(model, PrizeListCopy.Public);

        // Act
        var pages = PrizeListDocument.Build(Heading, PrintedAt, content).GenerateImages().ToList();

        // Assert
        pages.Count.ShouldBeGreaterThan(1);
    }

    [Theory(DisplayName = "Subtitle should give the center and dates")]
    [InlineData("2026-10-17", "2026-10-17", "Sample Lanes", "Prize list, Sample Lanes, October 17, 2026", TestDisplayName = "One day")]
    [InlineData("2026-10-17", "2026-10-18", null, "Prize list, October 17 to 18, 2026", TestDisplayName = "Two days, no center")]
    [InlineData("2026-10-31", "2026-11-01", null, "Prize list, October 31 to November 1, 2026", TestDisplayName = "Two months")]
    [InlineData("2026-12-31", "2027-01-01", null, "Prize list, December 31, 2026 to January 1, 2027", TestDisplayName = "Two years")]
    public void Subtitle_ShouldDescribeDates(string start, string end, string? center, string expected)
    {
        // Arrange
        var heading = new TournamentReportHeading(
            "Sample", center,
            DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture), null);

        // Act
        var subtitle = PrizeListDocument.Subtitle(heading);

        // Assert
        subtitle.ShouldBe(expected);
    }
}