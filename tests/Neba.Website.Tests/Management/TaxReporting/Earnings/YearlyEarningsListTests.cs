using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

using Refit;

using static Neba.Website.Tests.Management.TaxReporting.Earnings.TaxEarningsHost;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsListTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "A row from the API should show the bowler's name and total")]
    public void Row_ShouldShowNameAndTotal_WhenListLoads()
    {
        // Arrange
        _host.SetupRows(YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Adams, Amy", tournamentPrizeMoney: 2_000m, seriesPayouts: 345.67m));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(RowButton).Count.ShouldBe(1));
        cut.Find(".earn-who-text").TextContent.Trim().ShouldStartWith("Adams, Amy");
        cut.Find("tbody tr td.earn-num b").TextContent.ShouldBe("$2,345.67");
    }

    [Theory(DisplayName = "An empty list should say why in the filter's own words, with no table or pager")]
    [InlineData(YearlyEarningsFilterValues.All, "No bowler has earnings in 2026 yet.", TestDisplayName = "All")]
    [InlineData(YearlyEarningsFilterValues.AtOrOver, "No bowler is at or over the threshold.", TestDisplayName = "At or over")]
    [InlineData(YearlyEarningsFilterValues.AtOrOverNoSsn, "Every bowler at or over the threshold has an SSN on file.", TestDisplayName = "At or over, no SSN")]
    [InlineData(YearlyEarningsFilterValues.LeftOut, "No bowler with earnings is left out.", TestDisplayName = "Left out")]
    public void Empty_ShouldSayWhy_WhenListHasNoRows(string filter, string text)
    {
        // Arrange
        _host.SetupRows();

        // Act
        var cut = _host.Render("?year=2026&filter=" + filter);

        // Assert
        cut.WaitForAssertion(() => cut.Find(".earn-empty b").TextContent.ShouldBe(text));
        cut.FindAll("table").ShouldBeEmpty();
        cut.FindAll("nav.mgmt-pager").ShouldBeEmpty();
    }

    [Theory(DisplayName = "An empty at-or-over list in a year with no threshold should say there is no threshold")]
    [InlineData(false, TestDisplayName = "Known from the figures")]
    [InlineData(true, TestDisplayName = "Figures failed: known from the year list")]
    public void Empty_ShouldSayNoThreshold_WhenYearHasNone(bool figuresFail)
    {
        // Arrange
        _host.SetupYears(TaxYearResponseFactory.Create(year: 2026, noThreshold: true, isCurrent: true));
        _host.SetupSummary(2026, figuresFail
            ? _host.Responses.Failed<TaxYearDetailResponse>(HttpStatusCode.InternalServerError)
            : _host.Responses.Ok(TaxYearDetailResponseFactory.Create(year: 2026, noThreshold: true, atOrOverCount: 0, atOrOverWithoutSsnCount: 0)));
        _host.SetupRows();

        // Act
        var cut = _host.Render("?year=2026&filter=atOrOver");

        // Assert
        cut.WaitForAssertion(() =>
            cut.Find(".earn-empty b").TextContent.ShouldBe("No threshold set for this year, so no bowler is over it."));
    }

    [Fact(DisplayName = "A failed list should offer to try again, in fixed words")]
    public async Task List_ShouldOfferRetry_WhenItFails()
    {
        // Arrange
        var failed = _host.Responses.Failed<PaginationResponse<YearlyEarningsListItemResponse>>(HttpStatusCode.InternalServerError);
        var worked = _host.Responses.Ok(PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([Row("Adams, Amy")]));
        var queue = new Queue<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>>([failed, worked]);
        _host.SetupLists((_, _, _) => Task.FromResult(queue.Dequeue()));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() =>
            cut.Find(".earn-empty[role=alert] p").TextContent.ShouldBe("The earnings could not be loaded."));
        cut.FindAll("nav.mgmt-pager").ShouldBeEmpty();

        // Act
        await cut.Find(".earn-empty[role=alert] button").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(RowButton).Count.ShouldBe(1));
        _host.ListCalls.Count.ShouldBe(2);
        cut.FindAll(".earn-empty").ShouldBeEmpty();
    }

    [Theory(DisplayName = "The threshold line should show only on All with earnings")]
    [InlineData(YearlyEarningsFilterValues.All, true, "Sorted by total. The red line marks the threshold.", TestDisplayName = "All")]
    [InlineData(YearlyEarningsFilterValues.AtOrOver, false, "Sorted by total.", TestDisplayName = "At or over")]
    [InlineData(YearlyEarningsFilterValues.LeftOut, false, "Sorted by total.", TestDisplayName = "Left out")]
    public void Line_ShouldShowOnlyOnAll_WhenThresholdIsSet(string filter, bool hasLine, string sorted)
    {
        // Arrange
        _host.SetupRows(Row("Adams, Amy", total: 2_500m), Row("Baker, Bo", total: 1_800m));

        // Act
        var cut = _host.Render("?year=2026&filter=" + filter);

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(RowButton).Count.ShouldBe(2));
        cut.FindAll("tbody tr").Select(row => row.ClassList.Contains("earn-line"))
            .ShouldBe(hasLine ? [false, true, false] : [false, false]);
        cut.Find(".earn-sorted").TextContent.ShouldBe(sorted);
    }

    [Fact(DisplayName = "With the figures failed, the line should use the year list's threshold")]
    public void Line_ShouldUseYearListThreshold_WhenFiguresFail()
    {
        // Arrange
        _host.SetupSummary(2025, _host.Responses.Failed<TaxYearDetailResponse>(HttpStatusCode.InternalServerError));
        _host.SetupRows(
            YearlyEarningsListItemResponseFactory.Create(bowlerName: "Adams, Amy", total: 700m, isAtOrOverThreshold: true),
            YearlyEarningsListItemResponseFactory.Create(bowlerName: "Baker, Bo", total: 500m, isAtOrOverThreshold: false));

        // Act
        var cut = _host.Render("?year=2025");

        // Assert
        cut.WaitForAssertion(() => cut.Find("tr.earn-line").TextContent.Trim()
            .ShouldBe("$600.00 threshold. Bowlers above this line are at or over it."));
    }

    [Theory(DisplayName = "The TIN status in the address should narrow the list, and an unknown one should not")]
    [InlineData(TinStatusValues.Failed, TinStatusValues.Failed, TestDisplayName = "Known")]
    [InlineData("nonsense", null, TestDisplayName = "Unknown")]
    public void TinStatus_ShouldBeSent_FromTheAddress(string inAddress, string? sent)
    {
        // Arrange
        _host.SetupRows(Row("Adams, Amy"));

        // Act
        var cut = _host.Render("?year=2026&tinStatus=" + inAddress);

        // Assert
        cut.WaitForAssertion(() => _host.TinStatusCalls.ShouldBe([sent]));
    }

    [Fact(DisplayName = "Picking a TIN status should put it in the address")]
    public async Task TinStatus_ShouldGoInTheAddress_WhenPicked()
    {
        // Arrange
        _host.SetupRows(Row("Adams, Amy"));
        var cut = _host.Render("?year=2026");

        // Act
        await cut.Find("select[aria-label='TIN status']").ChangeAsync(new() { Value = TinStatusValues.Failed });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/tax/earnings?year=2026&tinStatus=failed");
    }

    [Theory(DisplayName = "The list should re-read each minute only while a shown bowler is Pending")]
    [InlineData(TinStatusValues.Pending, 2, TestDisplayName = "Pending")]
    [InlineData(TinStatusValues.Verified, 1, TestDisplayName = "Nothing waiting")]
    public async Task List_ShouldReread_OnlyWhilePending(string status, int reads)
    {
        // Arrange
        _host.SetupRows(YearlyEarningsListItemResponseFactory.Create(tinStatus: status));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.FindAll(RowButton).Count.ShouldBe(1));

        // Act
        _host.Time.Advance(TimeSpan.FromSeconds(60));

        // Assert
        await cut.WaitForAssertionAsync(() => _host.ListCalls.Count.ShouldBe(reads));
    }

    [Fact(DisplayName = "A failed re-read should keep the rows")]
    public async Task Reread_ShouldKeepRows_WhenItFails()
    {
        // Arrange
        var loaded = _host.Responses.Ok(PaginationResponseFactory.Create<YearlyEarningsListItemResponse>(
            [YearlyEarningsListItemResponseFactory.Create(tinStatus: TinStatusValues.Pending)]));
        var failed = _host.Responses.Failed<PaginationResponse<YearlyEarningsListItemResponse>>(HttpStatusCode.InternalServerError);
        var queue = new Queue<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>>([loaded, failed]);
        _host.SetupLists((_, _, _) => Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek()));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.FindAll(RowButton).Count.ShouldBe(1));

        // Act
        _host.Time.Advance(TimeSpan.FromSeconds(60));

        // Assert
        await cut.WaitForAssertionAsync(() => _host.ListCalls.Count.ShouldBe(2));
        cut.FindAll(RowButton).Count.ShouldBe(1);
    }
}
