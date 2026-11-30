using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesDisplayComponentTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public SeriesDisplayComponentTests() => _ctx.JSInterop.Mode = JSRuntimeMode.Loose;

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "A standings row with no position should be labelled In the finale")]
    public void Standings_ShouldLabelAFinalistWithNoPosition()
    {
        // Arrange
        var row = new SeriesStandingViewModel("f1", "Fin One", null, null, null, null, IsFinalist: true);

        // Act
        var cut = _ctx.Render<SeriesFinalStandings>(p => p
            .Add(x => x.Rows, [row])
            .Add(x => x.OpenGroups, new HashSet<string> { SeriesStandingsGroup.FinaleKey })
            .Add(x => x.OnToggle, EventCallback<string>.Empty));

        // Assert
        cut.Find(".series-standings__in-finale").TextContent.ShouldBe(SeriesDisplay.InTheFinale);
    }

    [Fact(DisplayName = "An empty public point list should say nobody advanced on points")]
    public void ResultsTable_ShouldExplainAnEmptyPointList()
    {
        // Arrange
        var list = new PublicPointsListViewModel(new DateOnly(2025, 6, 28), []);

        // Act
        var cut = _ctx.Render<SeriesStageResultsTable>(p => p.Add(x => x.PointsList, list));

        // Assert
        cut.Find(".series-results__empty").TextContent.ShouldBe("No bowlers advanced on points.");
    }

    [Fact(DisplayName = "A public tournament nobody advanced from should say so")]
    public void ResultsTable_ShouldExplainAStageWithNoAdvancers()
    {
        // Arrange
        var stage = StageAdvancersViewModelFactory.Create();

        // Act
        var cut = _ctx.Render<SeriesStageResultsTable>(p => p.Add(x => x.Stage, stage));

        // Assert
        cut.Find(".series-results__empty").TextContent.ShouldBe(SeriesDisplay.NoFieldEntries);
    }

    [Theory(DisplayName = "The admin point list output should say when it is pending or out of date")]
    [InlineData("Pending", false, "points-list-pending", TestDisplayName = "pending")]
    [InlineData("Computed", true, "points-list-stale-note", TestDisplayName = "stale")]
    public void Output_ShouldExplainThePointListState(string status, bool isStale, string testId)
    {
        // Arrange
        var list = PointsListViewModelFactory.Create(status: status, isStale: isStale);

        // Act
        var cut = _ctx.Render<SeriesStageOutput>(p => p
            .Add(x => x.PointsList, list)
            .Add(x => x.CanManage, false)
            .Add(x => x.IsBusy, false));

        // Assert
        cut.FindAll($"[data-testid='{testId}']").ShouldHaveSingleItem();
    }
}