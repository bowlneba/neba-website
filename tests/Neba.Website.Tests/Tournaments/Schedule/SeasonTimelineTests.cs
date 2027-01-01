using Bunit;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Neba.ServiceDefaults.Time;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Schedule;

namespace Neba.Website.Tests.Tournaments.Schedule;

[UnitTest]
[Component("Website.Tournaments.Schedule.SeasonTimeline")]
public sealed class SeasonTimelineTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public SeasonTimelineTests() => _ctx.Services.AddSingleton(TimeProvider.System);

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should render one timeline dot per tournament")]
    public void Render_ShouldShowOneDotPerTournament_WhenTournamentsProvided()
    {
        // Arrange
        var tournaments = SeasonTournamentViewModelFactory.Bogus(3, seed: 2101).ToList();

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Add(p => p.Tournaments, tournaments));

        // Assert
        cut.FindAll(".season-timeline__dot").Count.ShouldBe(3);
    }

    [Fact(DisplayName = "Should show the Completed legend entry by default")]
    public void Render_ShouldShowCompletedLegend_ByDefault()
    {
        // Arrange
        var tournaments = SeasonTournamentViewModelFactory.Bogus(1, seed: 2103).ToList();

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Add(p => p.Tournaments, tournaments));

        // Assert
        cut.FindAll(".season-timeline__legend-item--completed").Count.ShouldBe(1);
        cut.FindAll(".season-timeline__legend-item--upcoming").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should hide the Completed legend entry when ShowCompletedLegend is false")]
    public void Render_ShouldHideCompletedLegend_WhenShowCompletedLegendIsFalse()
    {
        // Arrange
        var tournaments = SeasonTournamentViewModelFactory.Bogus(1, seed: 2104).ToList();

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Add(p => p.Tournaments, tournaments)
            .Add(p => p.ShowCompletedLegend, false));

        // Assert
        cut.FindAll(".season-timeline__legend-item--completed").ShouldBeEmpty();
        cut.FindAll(".season-timeline__legend-item--upcoming").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should use role group instead of role img so per-dot semantics are not suppressed")]
    public void Render_ShouldUseRoleGroup_NotRoleImg()
    {
        // Arrange
        var tournaments = SeasonTournamentViewModelFactory.Bogus(1, seed: 2102).ToList();

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Add(p => p.Tournaments, tournaments));

        // Assert
        cut.Find(".season-timeline").GetAttribute("role").ShouldBe("group");
    }

    [Fact(DisplayName = "Should show tooltip on dot hover and hide on mouse out")]
    public void Tooltip_ShouldShowAndHide_WhenDotHoveredThenMouseOut()
    {
        // Arrange
        var tournament = SeasonTournamentViewModelFactory.Create();

        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Add(p => p.Tournaments, [tournament]));

        var dot = cut.Find(".season-timeline__dot");

        // Act
        dot.TriggerEvent("onmouseover", new MouseEventArgs());

        // Assert
        cut.Find(".season-timeline__tooltip").TextContent.ShouldContain(tournament.Name);

        dot.TriggerEvent("onmouseout", new MouseEventArgs());

        cut.FindAll(".season-timeline__tooltip").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should render merged season month order when season is 2020-21")]
    public void Render_ShouldUseMergedMonthLabels_WhenSeasonIsMerged()
    {
        // Arrange
        var tournament = SeasonTournamentViewModelFactory.Create(season: "2020-21");

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, "2020-21")
            .Add(p => p.Tournaments, [tournament]));

        // Assert
        cut.Markup.ShouldContain("Sep");
        cut.Markup.ShouldContain("Aug");
    }

    [Fact(DisplayName = "Should render today marker when today falls within the season")]
    public void Render_ShouldShowTodayMarker_WhenTodayIsInSeason()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var tournament = SeasonTournamentViewModelFactory.Create(season: currentYear);

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, currentYear)
            .Add(p => p.Tournaments, [tournament]));

        // Assert
        cut.FindAll(".season-timeline__today-marker").Count.ShouldBe(1);
        cut.Markup.ShouldContain("Today");
    }

    [Fact(DisplayName = "Should not render today marker when season is in the past")]
    public void Render_ShouldNotShowTodayMarker_WhenSeasonIsInThePast()
    {
        // Arrange
        var pastYear = (NebaTime.Today(TimeProvider.System).Year - 2).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var tournament = SeasonTournamentViewModelFactory.Create(season: pastYear);

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, pastYear)
            .Add(p => p.Tournaments, [tournament]));

        // Assert
        cut.FindAll(".season-timeline__today-marker").Count.ShouldBe(0);
    }

    [Fact(DisplayName = "Should render completed dot class for past tournament and upcoming class for future")]
    public void Render_ShouldApplyCorrectDotClass_BasedOnTournamentStatus()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var pastDate = NebaTime.Today(TimeProvider.System).AddDays(-30);
        var futureDate = NebaTime.Today(TimeProvider.System).AddDays(30);

        var pastTournament = SeasonTournamentViewModelFactory.Create(
name: "Past Open", season: currentYear, startDate: pastDate, endDate: pastDate);
        var futureTournament = SeasonTournamentViewModelFactory.Create(
name: "Future Open", season: currentYear, startDate: futureDate, endDate: futureDate);

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, currentYear)
            .Add(p => p.Tournaments, [pastTournament, futureTournament]));

        // Assert
        cut.FindAll(".season-timeline__dot--completed").Count.ShouldBe(1);
        cut.FindAll(".season-timeline__dot--upcoming").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should render empty timeline without crashing when no tournaments provided")]
    public void Render_ShouldRenderEmptyTimeline_WhenTournamentsIsEmpty()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, currentYear)
            .Add(p => p.Tournaments, []));

        // Assert
        cut.FindAll(".season-timeline__dot").Count.ShouldBe(0);
        cut.Find(".season-timeline").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should show tooltip on keyboard focus and hide on blur")]
    public void Tooltip_ShouldShowAndHide_WhenDotFocusedThenBlurred()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var tournament = SeasonTournamentViewModelFactory.Create(season: currentYear);

        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, currentYear)
            .Add(p => p.Tournaments, [tournament]));

        var dot = cut.Find(".season-timeline__dot");

        // Act
        dot.TriggerEvent("onfocus", new Microsoft.AspNetCore.Components.Web.FocusEventArgs());

        // Assert
        cut.Find(".season-timeline__tooltip").TextContent.ShouldContain(tournament.Name);

        dot.TriggerEvent("onblur", new Microsoft.AspNetCore.Components.Web.FocusEventArgs());

        cut.FindAll(".season-timeline__tooltip").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Should pluralize tournament count in timeline aria-label")]
    [InlineData(1, "1 tournament.")]
    [InlineData(2, "2 tournaments.")]
    public void Render_ShouldPluralizeTournamentCount_InTimelineAriaLabel(int count, string expected)
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var tournaments = Enumerable.Range(0, count)
            .Select(_ => SeasonTournamentViewModelFactory.Create(season: currentYear))
            .ToList();

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, currentYear)
            .Add(p => p.Tournaments, tournaments));

        // Assert
        (cut.Find(".season-timeline").GetAttribute("aria-label") ?? string.Empty).ShouldContain(expected);
    }

    [Fact(DisplayName = "Should include tournament name and status in dot aria-label")]
    public void Render_ShouldIncludeNameAndStatusInDotAriaLabel()
    {
        // Arrange
        var currentYear = NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var futureDate = NebaTime.Today(TimeProvider.System).AddDays(30);
        var tournament = SeasonTournamentViewModelFactory.Create(
name: "Spring Open", season: currentYear, startDate: futureDate, endDate: futureDate);

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, currentYear)
            .Add(p => p.Tournaments, [tournament]));

        // Assert
        var dot = cut.Find(".season-timeline__dot");
        var ariaLabel = dot.GetAttribute("aria-label") ?? string.Empty;

        ariaLabel.ShouldContain("Spring Open");
        ariaLabel.ShouldContain("upcoming");
    }

    [Fact(DisplayName = "Should mark today in the ending season while UTC is already in the next year")]
    public void Render_ShouldShowTodayMarker_WhenUtcIsAlreadyNextYear()
    {
        // Arrange
        _ctx.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero)));
        var tournament = SeasonTournamentViewModelFactory.Create(season: "2026");

        // Act
        var cut = _ctx.Render<SeasonTimeline>(parameters => parameters
            .Add(p => p.Season, "2026")
            .Add(p => p.Tournaments, [tournament]));

        // Assert
        cut.FindAll(".season-timeline__today-marker").Count.ShouldBe(1);
    }
}
