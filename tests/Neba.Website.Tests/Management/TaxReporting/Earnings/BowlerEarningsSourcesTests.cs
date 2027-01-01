using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

using Refit;

using static Neba.Website.Tests.Management.TaxReporting.Earnings.TaxEarningsHost;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

/// <summary>A bowler's sources: drawn by the component, and loaded by the page when a row opens.</summary>
[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class BowlerEarningsSourcesTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    private IRenderedComponent<BowlerEarningsSources> RenderSources(OpenBowlerSources sources, Action? onRetry = null)
        => _host.Ctx.Render<BowlerEarningsSources>(parameters => parameters
            .Add(p => p.Sources, sources)
            .Add(p => p.OnRetry, onRetry ?? (() => { })));

    private static OpenBowlerSources Loaded(BowlerYearlyEarningsResponse earnings) => new(EarningsLoadState.Loaded, earnings);

    // ---- The component ----

    [Fact(DisplayName = "Sources should list tournaments then Series payouts with dates, place, position and cents")]
    public void Sources_ShouldListBothKinds_WhenBowlerHasThem()
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: [TournamentEarningResponseFactory.Create(
                tournamentName: "Spring Open", endDate: new DateOnly(2026, 6, 7), place: 3, amount: 1_200m)],
            seriesPayoutEarnings: [SeriesPayoutEarningResponseFactory.Create(
                seriesName: "Fall Series", payoutDate: new DateOnly(2026, 10, 4), position: 2, amount: 750.5m)]);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Tournaments", "Series payouts"]);
        var items = cut.FindAll(".src-list li");
        items.Count.ShouldBe(2);
        items[0].QuerySelector("span")!.TextContent.ShouldBe("Spring Open ended Jun 7, 2026, 3rd place");
        items[0].QuerySelector(".src-amount")!.TextContent.ShouldBe("$1,200.00");
        items[1].QuerySelector("span")!.TextContent.ShouldBe("Fall Series paid Oct 4, 2026, 2nd position");
        items[1].QuerySelector(".src-amount")!.TextContent.ShouldBe("$750.50");
    }

    [Fact(DisplayName = "Side prizes should list between the two, each saying what it was for")]
    public void Sources_ShouldListSidePrizes()
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(sidePrizeEarnings:
        [
            SidePrizeEarningResponseFactory.Create(kind: "HighSideCut"),
            SidePrizeEarningResponseFactory.Create(kind: "UnusedEntry"),
            SidePrizeEarningResponseFactory.Create(kind: "TitleEntryCash", isScholarship: true)
        ]);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent)
            .ShouldBe(["Tournaments", "Side prizes", "Series payouts"]);
        cut.FindAll(".src-list")[1].QuerySelectorAll("li > span").Select(item => item.TextContent).ShouldBe(
        [
            "Sample Open ended Jun 7, 2026, high side cut",
            "Sample Open ended Jun 7, 2026, unused Tournament of Champions entry",
            "Sample Open ended Jun 7, 2026, title entry cash, scholarship, not counted"
        ]);
    }

    [Fact(DisplayName = "Side prizes alone should not read as no earnings")]
    public void Sources_ShouldShowSidePrizes_WhenNothingElse()
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: [], seriesPayoutEarnings: [],
            sidePrizeEarnings: [SidePrizeEarningResponseFactory.Create()]);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.Markup.ShouldNotContain("No earnings this year.");
        cut.Find(".src-amount").TextContent.ShouldBe("$50.00");
    }

    [Fact(DisplayName = "Side prize fund wins should list under their own heading and not read as no earnings")]
    public void Sources_ShouldListSideFundWins()
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: [], seriesPayoutEarnings: [],
            sideFundEarnings:
            [
                SideFundEarningResponseFactory.Create(),
                SideFundEarningResponseFactory.Create(isScholarship: true)
            ]);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.Markup.ShouldNotContain("No earnings this year.");
        cut.Find("h2").TextContent.ShouldBe("Side prize funds");
        cut.FindAll(".src-list li > span").Select(item => item.TextContent).ShouldBe(
        [
            "Sample Open ended Jun 7, 2026, Youth Prize Fund",
            "Sample Open ended Jun 7, 2026, Youth Prize Fund, scholarship, not counted"
        ]);
    }

    [Theory(DisplayName = "The scholarship box should show only to staff who can file, for a bowler who may take it")]
    [InlineData(true, true, 1, TestDisplayName = "Editor, youth bowler")]
    [InlineData(true, false, 0, TestDisplayName = "Editor, adult bowler")]
    [InlineData(false, true, 0, TestDisplayName = "Viewer, youth bowler")]
    public void Sources_ShouldShowScholarshipBox_WhenAllowed(bool canEdit, bool canTake, int boxes)
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(canTakeScholarship: canTake);

        // Act
        var cut = _host.Ctx.Render<BowlerEarningsSources>(parameters => parameters
            .Add(p => p.Sources, Loaded(earnings))
            .Add(p => p.OnRetry, () => { })
            .Add(p => p.CanEdit, canEdit));

        // Assert
        cut.FindAll("input[type=checkbox]").Count.ShouldBe(boxes);
    }

    [Fact(DisplayName = "Checking the box should ask to mark that tournament, and a marked prize should say it is not counted")]
    public async Task Sources_ShouldReportChange_WhenBoxChecked()
    {
        // Arrange
        ScholarshipChange? change = null;
        var tournament = TournamentEarningResponseFactory.Create();
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: [tournament, TournamentEarningResponseFactory.Create(isScholarship: true)],
            canTakeScholarship: true);
        var cut = _host.Ctx.Render<BowlerEarningsSources>(parameters => parameters
            .Add(p => p.Sources, Loaded(earnings))
            .Add(p => p.OnRetry, () => { })
            .Add(p => p.CanEdit, true)
            .Add(p => p.OnScholarshipChanged, asked => change = asked));

        // Act
        await cut.FindAll("input[type=checkbox]")[0].ChangeAsync(new ChangeEventArgs { Value = true });

        // Assert
        change.ShouldBe(new ScholarshipChange(earnings.BowlerId, tournament.TournamentId, true));
        cut.FindAll(".src-list li")[1].TextContent.ShouldContain("scholarship, not counted");
    }

    [Theory(DisplayName = "Save should show only while a tick is not saved, and should name the bowler")]
    [InlineData(true, TestDisplayName = "A change")]
    [InlineData(false, TestDisplayName = "No change")]
    public async Task Sources_ShouldOfferSave_WhenPending(bool hasChange)
    {
        // Arrange
        string? saved = null;
        var tournament = TournamentEarningResponseFactory.Create();
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: [tournament], canTakeScholarship: true);
        var pending = new Dictionary<string, bool>(StringComparer.Ordinal);
        if (hasChange)
        {
            pending[tournament.TournamentId] = true;
        }

        // Act
        var cut = _host.Ctx.Render<BowlerEarningsSources>(parameters => parameters
            .Add(p => p.Sources, Loaded(earnings))
            .Add(p => p.OnRetry, () => { })
            .Add(p => p.CanEdit, true)
            .Add(p => p.Pending, pending)
            .Add(p => p.OnSave, bowlerId => saved = bowlerId));
        if (hasChange)
        {
            await cut.Find(".src-save .neba-btn-primary").ClickAsync(new MouseEventArgs());
        }

        // Assert
        cut.FindAll(".src-save").Count.ShouldBe(hasChange ? 1 : 0);
        cut.Find("input[type=checkbox]").HasAttribute("checked").ShouldBe(hasChange);
        saved.ShouldBe(hasChange ? earnings.BowlerId : null);
    }

    [Theory(DisplayName = "Place should read as an ordinal")]
    [InlineData(1, "1st", TestDisplayName = "1st")]
    [InlineData(2, "2nd", TestDisplayName = "2nd")]
    [InlineData(3, "3rd", TestDisplayName = "3rd")]
    [InlineData(4, "4th", TestDisplayName = "4th")]
    [InlineData(11, "11th", TestDisplayName = "11th")]
    [InlineData(12, "12th", TestDisplayName = "12th")]
    [InlineData(13, "13th", TestDisplayName = "13th")]
    [InlineData(21, "21st", TestDisplayName = "21st")]
    [InlineData(22, "22nd", TestDisplayName = "22nd")]
    public void Sources_ShouldOrdinalizePlace_WhenShown(int place, string ordinal)
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: [TournamentEarningResponseFactory.Create(place: place)], seriesPayoutEarnings: []);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.Find(".src-list li span").TextContent.ShouldEndWith(", " + ordinal + " place");
    }

    [Theory(DisplayName = "Only the kinds the bowler has should get a heading")]
    [InlineData(true, false, "Tournaments", TestDisplayName = "Tournaments only")]
    [InlineData(false, true, "Series payouts", TestDisplayName = "Series payouts only")]
    public void Sources_ShouldHeadOnlyKindsPresent_WhenOneIsEmpty(bool hasTournaments, bool hasPayouts, string heading)
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: hasTournaments ? [TournamentEarningResponseFactory.Create()] : [],
            seriesPayoutEarnings: hasPayouts ? [SeriesPayoutEarningResponseFactory.Create()] : []);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.FindAll("h2").Select(h => h.TextContent).ShouldBe([heading]);
        cut.FindAll(".src-list li").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A bowler with no sources should say no earnings this year")]
    public void Sources_ShouldSayNoEarnings_WhenBothAreEmpty()
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(tournamentEarnings: [], seriesPayoutEarnings: []);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.Find("p.mgmt-muted").TextContent.ShouldBe("No earnings this year.");
        cut.FindAll("h2").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A bowler who is gone should say so, with no retry")]
    public void Sources_ShouldSayGone_WhenNotFound()
    {
        // Arrange
        // Act
        var cut = RenderSources(new OpenBowlerSources(EarningsLoadState.NotFound));

        // Assert
        cut.Find("p[role=status]").TextContent.ShouldBe("This bowler is no longer here.");
        cut.FindAll("button").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Sources that did not load should offer to try again")]
    [InlineData(EarningsLoadState.Failed, TestDisplayName = "Failed")]
    [InlineData(EarningsLoadState.Loaded, TestDisplayName = "Loaded with no body")]
    public async Task Sources_ShouldOfferRetry_WhenNotLoaded(EarningsLoadState state)
    {
        // Arrange
        var retries = 0;
        var cut = RenderSources(new OpenBowlerSources(state), () => retries++);
        cut.Find("[role=alert] span").TextContent.ShouldBe("This bowler's earnings could not be loaded.");

        // Act
        await cut.Find("[role=alert] button").ClickAsync(new MouseEventArgs());

        // Assert
        retries.ShouldBe(1);
    }

    [Fact(DisplayName = "Loading sources should show nothing at first, then a named skeleton")]
    public void Sources_ShouldShowSkeleton_WhenLoading()
    {
        // Arrange
        // Act
        var cut = RenderSources(OpenBowlerSources.Loading);

        // Assert
        cut.FindAll(".src-list, [role=alert], p").ShouldBeEmpty();
        cut.WaitForElement("[aria-label=\"Loading this bowler's earnings\"]");
    }

    // ---- The page opening a row ----

    [Fact(DisplayName = "The name should be a button that names its detail row and says whether it is open")]
    public async Task Row_ShouldExposeExpandedState_WhenOpened()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("false"));
        cut.Find(RowButton).GetAttribute("aria-controls").ShouldBe("earn-src-" + row.BowlerId);
        cut.FindAll("tr.earn-detail").ShouldBeEmpty();

        // Act
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));
        cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("true");
        var detail = cut.Find("tr.earn-detail");
        detail.Id.ShouldBe("earn-src-" + row.BowlerId);
        var cell = detail.QuerySelectorAll("td").ShouldHaveSingleItem();
        cell.GetAttribute("colspan").ShouldBe("6");
    }

    [Fact(DisplayName = "An open row should load its sources once, not on every render")]
    public async Task Row_ShouldLoadOnce_WhileOpen()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));

        // Act
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));
        await cut.Find(Pill).ClickAsync(new MouseEventArgs()); // a render that has nothing to do with the row

        // Assert
        _host.SourceCalls.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            call => call.Year.ShouldBe(2026),
            call => call.BowlerId.ShouldBe(row.BowlerId));
        cut.FindAll("tr.earn-detail").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Closing and opening a row again should close its detail and load once more")]
    public async Task Row_ShouldLoadAgain_WhenClosedAndReopened()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));

        // Act
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        var closed = cut.FindAll("tr.earn-detail").Count;
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());

        // Assert
        closed.ShouldBe(0);
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));
        _host.SourceCalls.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Several rows should stay open at once")]
    public async Task Row_ShouldOpenSeveral_WhenEachIsClicked()
    {
        // Arrange
        var first = Row("Adams, Amy");
        var second = Row("Baker, Bo");
        _host.SetupRows(first, second);
        _host.SetupSources(first);
        _host.SetupSources(second);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.FindAll(RowButton).Count.ShouldBe(2));

        // Act
        await cut.FindAll(RowButton)[0].ClickAsync(new MouseEventArgs());
        await cut.FindAll(RowButton)[1].ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("tr.earn-detail .srcs").Count.ShouldBe(2));
        cut.FindAll("tr.earn-detail").Select(detail => detail.Id)
            .ShouldBe(["earn-src-" + first.BowlerId, "earn-src-" + second.BowlerId]);
    }

    [Fact(DisplayName = "A bowler the API no longer has should say so in the open row")]
    public async Task Row_ShouldSayGone_WhenSourcesAreNotFound()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row.BowlerId, _host.Responses.Failed<BowlerYearlyEarningsResponse>(HttpStatusCode.NotFound));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));

        // Act
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() =>
            cut.Find("tr.earn-detail p[role=status]").TextContent.ShouldBe("This bowler is no longer here."));
    }

    [Fact(DisplayName = "Failed sources should load again from the row's Try again")]
    public async Task Row_ShouldRetrySources_WhenTheyFail()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row.BowlerId,
            _host.Responses.Failed<BowlerYearlyEarningsResponse>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(SourcesFor(row)));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail [role=alert]"));

        // Act
        await cut.Find("tr.earn-detail [role=alert] button").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));
        _host.SourceCalls.Count.ShouldBe(2);
        cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("true");
    }

    [Fact(DisplayName = "A filter change should close the open rows")]
    public async Task Filter_ShouldCloseOpenRows_WhenChanged()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));

        // Act
        await cut.Find(FilterSelect).ChangeAsync(new ChangeEventArgs { Value = "leftOut" });

        // Assert
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Filter.ShouldBe("leftOut"));
        cut.FindAll("tr.earn-detail").ShouldBeEmpty();
        cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("false");
    }

    [Fact(DisplayName = "A year change should cancel a row's loading sources and drop their late answer")]
    public async Task YearChange_ShouldCancelOpenSources_WhenTheyAnswerLate()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        var pending = new TaskCompletionSource<IApiResponse<BowlerYearlyEarningsResponse>>();
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.SetupSources(row.BowlerId, () => pending.Task);
#pragma warning restore VSTHRD003
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));
        var opening = cut.Find(RowButton).ClickAsync(new MouseEventArgs()); // finishes only when the sources answer
        await cut.WaitForAssertionAsync(() => _host.SourceCalls.ShouldHaveSingleItem());

        // Act
        await cut.Find(YearPicker).ChangeAsync(new ChangeEventArgs { Value = "2025" });
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Year.ShouldBe(2025));
        await cut.InvokeAsync(() => pending.SetResult(_host.Responses.Ok(SourcesFor(row))));
        await opening;

        // Assert
        _host.SourceCalls.ShouldHaveSingleItem().Token.IsCancellationRequested.ShouldBeTrue();
        cut.FindAll("tr.earn-detail").ShouldBeEmpty();
        cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("false");
    }
}