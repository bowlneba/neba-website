using System.Net;

using Bunit;

using Neba.Api.Contracts.Series.GetSeriesAdvancement;
using Neba.TestFactory.Attributes;
using Neba.Api.Contracts.Series.GetSeriesAdvancers;
using Neba.TestFactory.Series;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesAdvancersTests : IDisposable
{
    private readonly SeriesDetailHost _host = new();

    public void Dispose() => _host.Dispose();

    private void SetupPage()
        => _host.SetupDetailFor(SeriesAdvancementResponseFactory.Create(stages:
        [
            StageAdvancementResponseFactory.Create(stageId: "q1", order: 1),
            StageAdvancementResponseFactory.Create(stageId: "s1", order: 2, kind: "Survivor"),
        ]));

    /// <summary>With standings on the page the tournament cards start closed, so a test opens them.</summary>
    private static async Task OpenAllAsync(IRenderedComponent<SeriesDetail> cut)
    {
        for (var index = 0; index < cut.FindAll("[data-testid='series-stage-toggle']").Count; index++)
        {
            await cut.FindAll("[data-testid='series-stage-toggle']")[index].ClickAsync();
        }
    }

    [Fact(DisplayName = "Should show each settled Stage's names to an anonymous visitor, open, with no status badge or action button")]
    public void Advancers_ShouldShowNames_ForAnonymous()
    {
        // Arrange
        SetupPage();
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create(
        [
            StageAdvancersResponseFactory.Create("q1", 1, "Qualifying",
            [
                AdvancerResponseFactory.Create("b1", "Dave Smith", place: 1),
                AdvancerResponseFactory.Create("b2", "Pat Plain", place: null),
            ]),
            StageAdvancersResponseFactory.Create("s1", 2, "Survivor",
                [AdvancerResponseFactory.Create("b3", "Mia Alpha", place: null, blockTotal: 1500)]),
        ]));

        // Act
        var cut = _host.Render();

        // Assert
        var results = cut.FindAll("[data-testid='series-stage-results']");
        results.Count.ShouldBe(2);
        results[0].TextContent.ShouldContain("Dave Smith");
        results[0].TextContent.ShouldContain("1st");
        results[0].TextContent.ShouldContain("Pat Plain");
        results[0].TextContent.ShouldNotContain("Backfill");
        results[1].TextContent.ShouldContain("Mia Alpha");
        results[1].TextContent.ShouldContain("1500");
        cut.FindAll("[data-testid='stage-status']").ShouldBeEmpty();
        cut.FindAll("[data-testid='series-stage'] .series-act").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("Official");
        cut.Markup.ShouldNotContain("Computed");
    }

    [Fact(DisplayName = "Should show the Official point list as its own section after Qualifying, with points")]
    public void Advancers_ShouldShowThePointsList()
    {
        // Arrange
        SetupPage();
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create(
            [StageAdvancersResponseFactory.Create("q1", 1, "Qualifying", [AdvancerResponseFactory.Create("b1", "Dave Smith", place: 1)])],
            pointsList: new SeriesPointsListResponse
            {
                AsOf = new DateOnly(2025, 6, 28),
                Bowlers = [new PointsListBowlerResponse { BowlerId = "b2", BowlerName = "Pat Point", Points = 410 }],
            }));

        // Act
        var cut = _host.Render();

        // Assert
        var section = cut.Find("[data-testid='series-points-list']");
        section.TextContent.ShouldContain("Points as of 6/28/2025");
        section.TextContent.ShouldContain("Pat Point");
        section.TextContent.ShouldContain("410");
        cut.Find("[data-testid='series-stage-results']").TextContent.ShouldNotContain("Pat Point");
    }

    [Fact(DisplayName = "Should give the three-column Qualifying table no phone layout class, and give it to the Placement table")]
    public async Task Advancers_ShouldUsePhoneTableClass_WhenTableHasMoreThanThreeColumns()
    {
        // Arrange
        _host.SetupDetailFor(SeriesAdvancementResponseFactory.Create(stages:
        [
            StageAdvancementResponseFactory.Create(stageId: "q1", order: 1),
            StageAdvancementResponseFactory.Create(stageId: "q2", order: 2),
            StageAdvancementResponseFactory.Create(stageId: "p1", order: 3, kind: "Placement"),
        ]));
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create(
        [
            StageAdvancersResponseFactory.Create("q1", 1, "Qualifying",
            [
                AdvancerResponseFactory.Create("b1", "Dave Smith", place: 1),
                AdvancerResponseFactory.Create("b2", "Pat Plain", place: null),
            ]),
            StageAdvancersResponseFactory.Create("q2", 2, "Qualifying",
                [AdvancerResponseFactory.Create("b3", "Mia Alpha", place: 1)]),
            StageAdvancersResponseFactory.Create("p1", 3, "Placement",
                [AdvancerResponseFactory.Create("b4", "Lee Park", place: 2, position: 1, bowled: true)]),
        ]));

        // Act
        var cut = _host.Render();
        await OpenAllAsync(cut);

        // Assert
        var tables = cut.FindAll("[data-testid='series-stage-results'] table");
        tables.Count.ShouldBe(3);
        tables[0].ClassList.ShouldNotContain("neba-data-table");
        tables[1].ClassList.ShouldNotContain("neba-data-table");
        tables[2].ClassList.ShouldContain("neba-data-table");
    }

    [Fact(DisplayName = "Should group the tournaments by kind, one headed group for each kind present")]
    public void Advancers_ShouldGroupStagesByKind()
    {
        // Arrange
        SetupPage();

        // Act
        var cut = _host.Render();

        // Assert
        var groups = cut.FindAll("[data-testid='series-stage-group']");
        groups.Count.ShouldBe(2);
        groups[0].QuerySelector("h2")!.TextContent.ShouldContain(SeriesDisplay.GroupHeading("Qualifying"));
        groups[1].QuerySelector("h2")!.TextContent.ShouldContain(SeriesDisplay.GroupHeading("Survivor"));
        groups[0].QuerySelectorAll("[data-testid='series-stage']").Length.ShouldBe(1);
        groups[1].QuerySelectorAll("[data-testid='series-stage']").Length.ShouldBe(1);
    }

    [Fact(DisplayName = "Should name a Stage by its place in the season: the 2nd tournament, not Stage 2")]
    public void Advancers_ShouldNameStageByTournamentOrdinal()
    {
        // Arrange
        SetupPage();

        // Act
        var cut = _host.Render();

        // Assert
        var cards = cut.FindAll("[data-testid='series-stage']");
        cards[0].TextContent.ShouldContain("Qualifying · 1st tournament");
        cards[1].TextContent.ShouldContain("Survivor · 2nd tournament");
        cut.Markup.ShouldNotContain("· Stage");
    }

    [Fact(DisplayName = "Should collapse and reopen a Stage's results from its expander")]
    public void Advancers_ShouldToggleResults()
    {
        // Arrange
        SetupPage();
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create(
            [StageAdvancersResponseFactory.Create("q1", 1, "Qualifying", [AdvancerResponseFactory.Create("b1", "Dave Smith")])]));
        var cut = _host.Render();
        var toggle = cut.Find("[data-testid='series-stage'][data-stage-id='q1'] [data-testid='series-stage-toggle']");
        toggle.GetAttribute("aria-expanded").ShouldBe("true");
        toggle.GetAttribute("aria-controls").ShouldBe("series-results-q1");

        // Act
        toggle.Click();

        // Assert
        cut.FindAll("[data-testid='series-stage-results']").ShouldBeEmpty();
        cut.Find("[data-testid='series-stage'][data-stage-id='q1'] [data-testid='series-stage-toggle']")
            .HasAttribute("aria-controls").ShouldBeFalse();
        cut.Find("[data-testid='series-stage'][data-stage-id='q1'] [data-testid='series-stage-toggle']")
            .GetAttribute("aria-expanded").ShouldBe("false");

        // Act
        cut.Find("[data-testid='series-stage'][data-stage-id='q1'] [data-testid='series-stage-toggle']").Click();

        // Assert
        cut.FindAll("[data-testid='series-stage-results']").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should give a Stage with no results no expander")]
    public void Advancers_ShouldHideExpander_WhenStageHasNoResults()
    {
        // Arrange
        SetupPage();
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create(
            [StageAdvancersResponseFactory.Create("q1", 1, "Qualifying", [AdvancerResponseFactory.Create("b1", "Dave Smith")])]));

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll("[data-testid='series-stage-toggle']").Count.ShouldBe(1);
        cut.FindAll("[data-testid='series-stage'][data-stage-id='s1'] [data-testid='series-stage-toggle']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should list every Placement position, marking the finalists, not only the finalists")]
    public async Task Advancers_ShouldListEveryPlacementPosition()
    {
        // Arrange
        _host.SetupDetailFor(SeriesAdvancementResponseFactory.Create(stages:
            [StageAdvancementResponseFactory.Create(stageId: "p1", order: 1, kind: "Placement")]));
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create(
        [
            StageAdvancersResponseFactory.Create("p1", 1, "Placement",
            [
                AdvancerResponseFactory.Create("b1", "Dave Smith", place: 2, advanced: true, position: 1, bowled: true, isFinalist: true),
                AdvancerResponseFactory.Create("b2", "Pat Plain", place: 9, advanced: false, position: 2, bowled: false, isFinalist: false),
            ]),
        ]));

        // Act
        var cut = _host.Render();
        await OpenAllAsync(cut);

        // Assert
        var rows = cut.FindAll("[data-testid='series-stage-results'] [data-testid='series-advancer']");
        rows.Count.ShouldBe(2);
        rows[0].TextContent.ShouldContain("1st");
        rows[0].TextContent.ShouldContain("Dave Smith");
        rows[1].TextContent.ShouldContain("Pat Plain");
        rows[1].TextContent.ShouldContain("9th");
        cut.Markup.ShouldContain("Finalist");
    }

    [Fact(DisplayName = "Should say a finalist with no position is in the Finale, with dashes for the hidden tournament place and Bowled")]
    public async Task Advancers_ShouldHideFinalistDetails_WhenPositionIsHidden()
    {
        // Arrange
        _host.SetupDetailFor(SeriesAdvancementResponseFactory.Create(stages:
            [StageAdvancementResponseFactory.Create(stageId: "p1", order: 1, kind: "Placement")]));
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create(
        [
            StageAdvancersResponseFactory.Create("p1", 1, "Placement",
            [
                AdvancerResponseFactory.Create("b1", "Dave Smith", place: null, advanced: true, isFinalist: true),
                AdvancerResponseFactory.Create("b2", "Pat Plain", place: null, advanced: false, position: 5, isFinalist: false),
            ]),
        ]));

        // Act
        var cut = _host.Render();
        await OpenAllAsync(cut);

        // Assert
        var rows = cut.FindAll("[data-testid='series-stage-results'] [data-testid='series-advancer']");
        rows[0].QuerySelectorAll("td").Select(td => td.TextContent.Trim())
            .ShouldBe([SeriesDisplay.InTheFinale, "Dave Smith", "—", "—", "Yes"]);
        rows[1].QuerySelectorAll("td").Select(td => td.TextContent.Trim())
            .ShouldBe(["5th", "Pat Plain", "—", "—", "No"]);
    }

    [Fact(DisplayName = "Should leave out the results when no Stage is settled")]
    public void Advancers_ShouldHideResults_WhenNoStageSettled()
    {
        // Arrange
        SetupPage();

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll("[data-testid='series-stage-results']").ShouldBeEmpty();
        cut.FindAll(".series-stage-list li").Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Should leave out the results and keep the page when the advancers call fails")]
    public void Advancers_ShouldHideResults_WhenCallFails()
    {
        // Arrange
        SetupPage();
        _host.SetupAdvancersStatus(HttpStatusCode.InternalServerError);

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll("[data-testid='series-stage-results']").ShouldBeEmpty();
        cut.FindAll(".series-stage-list li").Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Should show the results to a signed-in user without Series.EditSeries")]
    public void Advancers_ShouldShow_WithoutEditSeries()
    {
        // Arrange
        SetupPage();
        _host.SignInWithoutEditSeries();
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create(
            [StageAdvancersResponseFactory.Create("q1", 1, "Qualifying")]));

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll("[data-testid='series-stage-results']").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should read the advancers once for a Series.EditSeries holder, for the Champion, and show the season rail instead of their results")]
    public void Advancers_ShouldLoadForChampionOnly_ForEditSeriesHolder()
    {
        // Arrange
        _host.SetupDetailFor(SeriesAdvancementResponseFactory.Create());
        _host.SetupAdvancement(SeriesAdvancementResponseFactory.Create());
        _host.SignInAsManager();

        // Act
        var cut = _host.Render();

        // Assert
        _host.Api.Verify(x => x.GetSeriesAdvancersAsync(SeriesDetailHost.SeriesId, It.IsAny<CancellationToken>()), Times.Once);
        cut.FindAll("[data-testid='series-stage-results']").ShouldBeEmpty();
        cut.FindAll("[data-testid='series-standings']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should map advancers to the view model in Stage order")]
    public void Mapping_ShouldOrderStages()
    {
        // Arrange
        var response = SeriesAdvancersResponseFactory.Create(
        [
            StageAdvancersResponseFactory.Create("b", 2),
            StageAdvancersResponseFactory.Create("a", 1),
        ]);

        // Act
        var model = response.ToViewModel();

        // Assert
        model.Stages.Select(s => s.Id).ShouldBe(["a", "b"]);
    }

    // ---- Standings and the Champion ----

    private void SetupStandings(bool decided)
    {
        _host.SetupDetailFor(SeriesAdvancementResponseFactory.Create(stages:
            [StageAdvancementResponseFactory.Create(stageId: "p1", order: 1, kind: "Placement")]));
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create(
            [
                StageAdvancersResponseFactory.Create("p1", 1, "Placement",
                [
                    AdvancerResponseFactory.Create(
                        "b1", "Dave Smith", place: decided ? 2 : null, position: decided ? 1 : null, bowled: decided ? true : null,
                        isFinalist: true, amount: decided ? 1000m : null),
                    AdvancerResponseFactory.Create("b2", "Pat Plain", place: 4, advanced: false, position: 2, bowled: true, isFinalist: false, amount: 250m),
                ]),
            ],
            decided ? SeriesChampionResponseFactory.Create("b1", "Dave Smith") : null));
    }

    [Fact(DisplayName = "While only the Placement Round is Official the standings show the paid group open, the total so far and no Champion")]
    public void Standings_ShouldShowSoFar_BeforeTheFinale()
    {
        // Arrange
        SetupStandings(decided: false);

        // Act
        var cut = _host.Render();

        // Assert
        var section = cut.Find("[data-testid='series-standings']");
        section.QuerySelector("h2")!.TextContent.ShouldContain("Standings");
        section.QuerySelector("h2")!.TextContent.ShouldContain("Total paid so far$250");
        cut.FindAll("[data-testid='standings-group']").Count.ShouldBe(2);
        cut.Find("[data-group='below'] table").TextContent.ShouldContain("Pat Plain");
        cut.FindAll("[data-group='fin'] table").ShouldBeEmpty();
        cut.FindAll("[data-testid='series-champion']").ShouldBeEmpty();
        cut.FindAll("[data-testid='series-stage-results']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Once decided the page names the Champion with the amount and opens the Finale group")]
    public async Task Standings_ShouldNameChampion_WhenDecided()
    {
        // Arrange
        SetupStandings(decided: true);
        var cut = _host.Render();
        var banner = cut.Find("[data-testid='series-champion']").TextContent;
        var heading = cut.Find("[data-testid='series-standings'] h2").TextContent;
        var champion = cut.Find(".series-standings__champ").TextContent;

        // Act
        await cut.Find("[data-group='fin'] button").ClickAsync();

        // Assert
        banner.ShouldContain("Series Champion");
        banner.ShouldContain("Dave Smith");
        banner.ShouldContain("$1,000");
        heading.ShouldContain("Final standings");
        heading.ShouldContain("Total paid$1,250");
        champion.ShouldContain("Dave Smith");
        cut.FindAll("[data-group='fin'] table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show the prize fund card with its note and total to an anonymous visitor")]
    public void PrizeFund_ShouldShow_ForAnonymous()
    {
        // Arrange
        SetupPage();
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create([], prizeFund:
            [SeriesPrizeResponseFactory.Create(1, 500m), SeriesPrizeResponseFactory.Create(2, 250m)]));

        // Act
        var cut = _host.Render();

        // Assert
        var card = cut.Find("[data-testid='series-prize-fund']");
        card.TextContent.ShouldContain("Prize fund is subject to change until results are official.");
        card.TextContent.ShouldContain("1st");
        card.TextContent.ShouldContain("$250");
        cut.Find("[data-testid='series-prize-total']").TextContent.ShouldContain("$750");
    }

    [Fact(DisplayName = "Should show signed-in staff the same prize fund card")]
    public void PrizeFund_ShouldShow_ForStaff()
    {
        // Arrange
        SetupPage();
        _host.SignInAsManager();
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create([], prizeFund: [SeriesPrizeResponseFactory.Create(1, 500m)]));

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find("[data-testid='series-prize-fund']").TextContent.ShouldContain("$500");
    }

    [Fact(DisplayName = "Should show no prize fund card when there is nothing to show")]
    public void PrizeFund_ShouldBeAbsent_WhenEmpty()
    {
        // Arrange
        SetupPage();
        _host.SetupAdvancers(SeriesAdvancersResponseFactory.Create([]));

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll("[data-testid='series-prize-fund']").ShouldBeEmpty();
    }
}
