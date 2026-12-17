using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsTableTests : IDisposable
{
    private const decimal Threshold = 2_000m;
    private const string DataRows = "tbody tr:not(.earn-line):not(.earn-detail)";

    private readonly BunitContext _ctx = new();
    private readonly List<string> _filterChanges = [];
    private readonly List<string> _toggles = [];
    private readonly List<string> _tinStatusChanges = [];

    public void Dispose() => _ctx.Dispose();

    private sealed record Table(
        IReadOnlyCollection<YearlyEarningsListItemResponse> Rows,
        string Filter = YearlyEarningsFilterValues.All,
        bool NoThreshold = false,
        bool LoadFailed = false,
        TaxYearDetailResponse? Summary = null,
        IReadOnlyDictionary<string, OpenBowlerSources>? Open = null,
        string? TinStatus = null);

    private IRenderedComponent<YearlyEarningsTable> Render(Table table)
        => _ctx.Render<YearlyEarningsTable>(parameters => parameters
            .Add(p => p.Year, 2026)
            .Add(p => p.Filter, table.Filter)
            .Add(p => p.Summary, table.Summary)
            .Add(p => p.ThresholdAmount, table.NoThreshold ? null : Threshold)
            .Add(p => p.HasNoThreshold, table.NoThreshold)
            .Add(p => p.Result, table.LoadFailed ? null : PaginationResponseFactory.Create(table.Rows))
            .Add(p => p.IsLoading, false)
            .Add(p => p.LoadFailed, table.LoadFailed)
            .Add(p => p.Open, table.Open ?? new Dictionary<string, OpenBowlerSources>())
            .Add(p => p.TinStatus, table.TinStatus)
            .Add(p => p.OnTinStatusChanged, status => _tinStatusChanges.Add(status))
            .Add(p => p.PageHref, page => "/p?page=" + page)
            .Add(p => p.OnFilterChanged, filter => _filterChanges.Add(filter))
            .Add(p => p.OnRetry, () => { })
            .Add(p => p.OnToggle, id => _toggles.Add(id))
            .Add(p => p.OnRetrySources, _ => { }));

    [Fact(DisplayName = "A row should show money in cents, the TIN pill and the threshold badge")]
    public void Row_ShouldShowEachColumn_WhenRendered()
    {
        // Arrange
        var over = YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Adams, Amy", tournamentPrizeMoney: 2_500m, seriesPayouts: 0m, hasSsnOnFile: false);
        var under = YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Baker, Bo", tournamentPrizeMoney: 900m, seriesPayouts: 100.5m, hasSsnOnFile: true);

        // Act
        var cut = Render(new Table([over, under], Filter: YearlyEarningsFilterValues.AtOrOver));

        // Assert
        var rows = cut.FindAll(DataRows);
        var first = rows[0].QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).Skip(1).ToList();
        first.ShouldBe(["$2,500.00", "No SSN", "At or over", "$2,500.00", "$0.00"]);
        rows[0].QuerySelector(".mgmt-pill-bad")!.TextContent.ShouldBe("No SSN");
        rows[0].QuerySelector(".earn-over").ShouldNotBeNull();
        rows[0].QuerySelectorAll("td")[5].QuerySelector(".mgmt-muted")!.TextContent.ShouldBe("$0.00");
        var second = rows[1].QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).Skip(1).ToList();
        second.ShouldBe(["$1,000.50", "Unverified", "Under", "$900.00", "$100.50"]);
        rows[1].QuerySelector(".mgmt-pill-bad").ShouldBeNull();
    }

    [Theory(DisplayName = "A bowler 18 or under should be tagged beside the name")]
    [InlineData(true, 1, TestDisplayName = "Under 18")]
    [InlineData(false, 0, TestDisplayName = "Adult")]
    public void Row_ShouldTagEighteenOrUnder(bool isEighteenOrUnder, int tags)
    {
        // Arrange
        var row = YearlyEarningsListItemResponseFactory.Create(isEighteenOrUnder: isEighteenOrUnder);

        // Act
        var cut = Render(new Table([row]));

        // Assert
        cut.FindAll(".earn-minor").Count.ShouldBe(tags);
    }

    [Fact(DisplayName = "A left-out bowler should carry each reason under the name and Left out in the threshold column")]
    public void Row_ShouldShowLeftOutReasons_WhenBowlerIsLeftOut()
    {
        // Arrange
        var row = YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Cole, Cy",
            leftOutReasons: [LeftOutReasonValues.Deceased, LeftOutReasonValues.OutsideUnitedStates]);

        // Act
        var cut = Render(new Table([row], Filter: YearlyEarningsFilterValues.LeftOut));

        // Assert
        var tr = cut.Find(DataRows);
        tr.QuerySelectorAll(".earn-out").Select(reason => reason.TextContent)
            .ShouldBe(["Left out: deceased", "Left out: address outside the US"]);
        tr.QuerySelectorAll("td")[3].TextContent.Trim().ShouldBe("Left out");
        tr.ClassList.ShouldContain("earn-left");
    }

    [Fact(DisplayName = "The line row should be one six-column cell with the threshold in cents")]
    public void Line_ShouldBeOneCell_WhenShown()
    {
        // Arrange
        var rows = new[]
        {
            YearlyEarningsListItemResponseFactory.Create(total: 3_000m),
            YearlyEarningsListItemResponseFactory.Create(total: 2_000m),
            YearlyEarningsListItemResponseFactory.Create(total: 1_999.99m),
        };

        // Act
        var cut = Render(new Table(rows));

        // Assert
        cut.FindAll("tbody tr").Select(tr => tr.ClassList.Contains("earn-line")).ShouldBe([false, false, true, false]);
        var cell = cut.Find("tr.earn-line").QuerySelectorAll("td").ShouldHaveSingleItem();
        cell.GetAttribute("colspan").ShouldBe("6");
        cell.TextContent.Trim().ShouldBe("$2,000.00 threshold. Bowlers above this line are at or over it.");
        cut.Find(".earn-sorted").TextContent.ShouldBe("Sorted by total. The red line marks the threshold.");
    }

    [Fact(DisplayName = "A left-out bowler with a high total should stay above the line, marked Left out")]
    public void Line_ShouldKeepLeftOutHighTotalAbove_WhenTotalIsOver()
    {
        // Arrange
        var leftOut = YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Cole, Cy", total: 3_000m, isAtOrOverThreshold: false, leftOutReasons: [LeftOutReasonValues.Deceased]);
        var under = YearlyEarningsListItemResponseFactory.Create(bowlerName: "Baker, Bo", total: 1_000m);

        // Act
        var cut = Render(new Table([leftOut, under]));

        // Assert
        cut.FindAll("tbody tr").Select(tr => tr.ClassList.Contains("earn-line")).ShouldBe([false, true, false]);
        cut.FindAll(DataRows)[0].QuerySelectorAll("td")[3].TextContent.Trim().ShouldBe("Left out");
    }

    [Theory(DisplayName = "No line should show off All, without a threshold, or where the boundary is on another page")]
    [InlineData(YearlyEarningsFilterValues.AtOrOver, false, 3_000, 1_000, "Sorted by total.", TestDisplayName = "Another filter")]
    [InlineData(YearlyEarningsFilterValues.All, true, 3_000, 1_000, "Sorted by total.", TestDisplayName = "No threshold")]
    [InlineData(YearlyEarningsFilterValues.All, false, 1_500, 1_000, "Sorted by total.", TestDisplayName = "Page starts under")]
    public void Line_ShouldNotShow_WhenRulesSayNo(string filter, bool noThreshold, int firstTotal, int secondTotal, string sorted)
    {
        // Arrange
        var rows = new[]
        {
            YearlyEarningsListItemResponseFactory.Create(total: firstTotal),
            YearlyEarningsListItemResponseFactory.Create(total: secondTotal),
        };

        // Act
        var cut = Render(new Table(rows, Filter: filter, NoThreshold: noThreshold));

        // Assert
        cut.FindAll("tr.earn-line").ShouldBeEmpty();
        cut.Find(".earn-sorted").TextContent.ShouldBe(sorted);
    }

    [Fact(DisplayName = "An open row's detail should be one six-column cell holding its sources")]
    public void Detail_ShouldBeOneCell_WhenRowIsOpen()
    {
        // Arrange
        var row = YearlyEarningsListItemResponseFactory.Create();
        var open = new Dictionary<string, OpenBowlerSources>
        {
            [row.BowlerId] = new(EarningsLoadState.Loaded, BowlerYearlyEarningsResponseFactory.Create()),
        };

        // Act
        var cut = Render(new Table([row], Open: open));

        // Assert
        var detail = cut.Find("tr.earn-detail");
        detail.QuerySelectorAll("td").ShouldHaveSingleItem().GetAttribute("colspan").ShouldBe("6");
        detail.QuerySelector(".srcs").ShouldNotBeNull();
        cut.Find(DataRows).ClassList.ShouldContain("earn-open");
    }

    [Fact(DisplayName = "Rows should get the pager under its own name")]
    public void Pager_ShouldShow_WhenThereAreRows()
    {
        // Arrange
        // Act
        var cut = Render(new Table([YearlyEarningsListItemResponseFactory.Create()]));

        // Assert
        cut.Find("nav.mgmt-pager").GetAttribute("aria-label").ShouldBe("Earnings pages");
    }

    [Theory(DisplayName = "An empty or failed list should have no pager")]
    [InlineData(false, TestDisplayName = "Empty")]
    [InlineData(true, TestDisplayName = "Failed")]
    public void Pager_ShouldHide_WhenNoRows(bool loadFailed)
    {
        // Arrange
        // Act
        var cut = Render(new Table([], LoadFailed: loadFailed));

        // Assert
        cut.FindAll("nav.mgmt-pager").ShouldBeEmpty();
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "The table should be a phone-ready data table")]
    public void Table_ShouldUseDataTableClass_WhenRendered()
    {
        // Arrange
        // Act
        var cut = Render(new Table([YearlyEarningsListItemResponseFactory.Create()]));

        // Assert
        cut.Find("table").ClassList.ShouldContain("neba-data-table");
        cut.FindAll("thead th").Count.ShouldBe(6);
    }

    [Fact(DisplayName = "Picking a filter should raise the filter it names")]
    public async Task Filter_ShouldRaiseChange_WhenPicked()
    {
        // Arrange
        var cut = Render(new Table([YearlyEarningsListItemResponseFactory.Create()]));

        // Act
        await cut.Find("select[aria-label=Show]").ChangeAsync(new ChangeEventArgs { Value = YearlyEarningsFilterValues.LeftOut });

        // Assert
        _filterChanges.ShouldBe([YearlyEarningsFilterValues.LeftOut]);
    }

    [Fact(DisplayName = "Clicking a row's arrow should raise that bowler's id")]
    public async Task Arrow_ShouldRaiseToggle_WhenClicked()
    {
        // Arrange
        var row = YearlyEarningsListItemResponseFactory.Create();
        var cut = Render(new Table([row]));

        // Act
        await cut.Find("button.earn-toggle").ClickAsync(new MouseEventArgs());

        // Assert
        _toggles.ShouldBe([row.BowlerId]);
    }

    [Fact(DisplayName = "A name should link to the bowler's tax record and say when it differs from the Software")]
    public void Name_ShouldLinkToTheRecord()
    {
        // Arrange
        var row = YearlyEarningsListItemResponseFactory.Create(differsFromSoftware: true);

        // Act
        var cut = Render(new Table([row]));

        // Assert
        cut.Find("a.earn-who").GetAttribute("href").ShouldBe(TaxEarningsModule.TaxRecordHref(row.BowlerId));
        cut.Find(".earn-differs").TextContent.ShouldBe("Differs from the Software");
    }

    [Fact(DisplayName = "Picking a TIN status should raise it")]
    public async Task TinStatus_ShouldRaiseChange_WhenPicked()
    {
        // Arrange
        var cut = Render(new Table([YearlyEarningsListItemResponseFactory.Create()]));

        // Act
        await cut.Find("select[aria-label='TIN status']").ChangeAsync(new ChangeEventArgs { Value = TinStatusValues.Failed });

        // Assert
        _tinStatusChanges.ShouldBe([TinStatusValues.Failed]);
    }

    [Fact(DisplayName = "An empty list narrowed by TIN status should say nothing matches")]
    public void Empty_ShouldSayNothingMatches_WhenNarrowedByTinStatus()
    {
        // Arrange
        // Act
        var cut = Render(new Table([], TinStatus: TinStatusValues.Failed));

        // Assert
        cut.Find(".earn-empty b").TextContent.ShouldBe("No bowler matches this filter.");
    }

    [Fact(DisplayName = "Without the year's figures the filter labels should carry no counts")]
    public void Filter_ShouldBePlain_WhenNoSummary()
    {
        // Arrange
        // Act
        var cut = Render(new Table([YearlyEarningsListItemResponseFactory.Create()]));

        // Assert
        cut.FindAll("select[aria-label=Show] option").Select(option => option.TextContent)
            .ShouldBe(["All with earnings", "At or over threshold", "At or over, no SSN", "Left out"]);
    }
}