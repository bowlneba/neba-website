using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Reports;

namespace Neba.Website.Tests.Tournaments.Portal.Reports;

[UnitTest]
[Component("Website.Tournaments.Portal.ReportsPage")]
public sealed class ReportMappingExtensionsTests
{
    [Theory(DisplayName = "The version should read as words")]
    [InlineData("Projected", "Projected", TestDisplayName = "Projected")]
    [InlineData("BeforeRollCall", "Before roll call", TestDisplayName = "Before roll call")]
    [InlineData("Final", "Final", TestDisplayName = "Final")]
    public void ToViewModel_ShouldWordTheVersion(string version, string expected)
    {
        // Arrange
        var response = TournamentReportResponseFactory.Create(version: version);

        // Act
        var report = response.ToViewModel();

        // Assert
        report.Version.ShouldBe(expected);
    }

    [Fact(DisplayName = "A report that cannot print should carry the reason and no version")]
    public void ToViewModel_ShouldHaveNoVersion_WhenReportCannotPrint()
    {
        // Arrange
        var response = TournamentReportResponseFactory.Create(cannotPrintReason: "Every squad must be scored first.");

        // Act
        var report = response.ToViewModel();

        // Assert
        report.Version.ShouldBeNull();
        report.CannotPrintReason.ShouldBe("Every squad must be scored first.");
        report.SavedCopy.ShouldBeNull();
    }

    [Theory(DisplayName = "The time a copy was saved should be Eastern")]
    [InlineData("2027-07-11T22:40:00Z", "Saved Jul 11, 2027 6:40 PM", TestDisplayName = "Daylight time")]
    [InlineData("2027-01-02T04:05:00Z", "Saved Jan 1, 2027 11:05 PM", TestDisplayName = "Standard time, the day before")]
    public void ToViewModel_ShouldSayWhenSavedInEasternTime(string savedAtUtc, string expected)
    {
        // Arrange
        var saved = SavedReportResponseFactory.Create(
            savedAtUtc: DateTimeOffset.Parse(savedAtUtc, System.Globalization.CultureInfo.InvariantCulture));

        // Act
        var copy = saved.ToViewModel(canRemake: true);

        // Assert
        copy.SavedText.ShouldBe(expected);
        copy.OutdatedText.ShouldBeNull();
    }

    [Fact(DisplayName = "An out of date copy should say when the data changed and what to do")]
    public void ToViewModel_ShouldSayTheCopyIsOld_WhenOutdated()
    {
        // Arrange
        var saved = SavedReportResponseFactory.Create(
            outdatedAtUtc: new DateTimeOffset(2027, 7, 11, 23, 2, 0, TimeSpan.Zero));

        // Act
        var copy = saved.ToViewModel(canRemake: true);

        // Assert
        copy.OutdatedText.ShouldBe(
            "Scores or match play changed Jul 11, 7:02 PM. A new copy is being made. If this message stays, choose Remake.");
    }

    [Fact(DisplayName = "An out of date copy with no Remake button should only say when the data changed")]
    public void ToViewModel_ShouldNotNameRemake_WhenItCannotBeRemade()
    {
        // Arrange
        var saved = SavedReportResponseFactory.Create(
            outdatedAtUtc: new DateTimeOffset(2027, 7, 11, 23, 2, 0, TimeSpan.Zero));

        // Act
        var copy = saved.ToViewModel(canRemake: false);

        // Assert
        copy.OutdatedText.ShouldBe("Scores or match play changed Jul 11, 7:02 PM.");
    }

    [Theory(DisplayName = "A round should count its sheets and those still waiting on a name")]
    [InlineData(1, 0, "1 sheet", false, false, TestDisplayName = "One sheet, all named")]
    [InlineData(16, 3, "16 sheets, 3 not yet determined", true, false, TestDisplayName = "Some waiting")]
    [InlineData(2, 2, "2 sheets, 2 not yet determined", true, true, TestDisplayName = "All waiting")]
    public void ToViewModel_ShouldCountTheSheets(int sheets, int undetermined, string text, bool has, bool all)
    {
        // Arrange
        var response = ReportRoundResponseFactory.Create(sheetCount: sheets, undeterminedCount: undetermined);

        // Act
        var round = response.ToViewModel();

        // Assert
        round.CountText.ShouldBe(text);
        round.HasUndetermined.ShouldBe(has);
        round.IsAllUndetermined.ShouldBe(all);
    }
}