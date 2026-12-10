using System.Globalization;
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.TaxReporting.Earnings;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.TaxReporting.Earnings.TaxEarningsHost;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    // ---- The address ----

    [Theory(DisplayName = "The address should decide the year, filter and page the list asks for")]
    [InlineData("", 2026, YearlyEarningsFilterValues.All, 1, TestDisplayName = "No query: the current year, all, page one")]
    [InlineData("?year=2025&filter=nonsense", 2025, YearlyEarningsFilterValues.All, 1, TestDisplayName = "Unknown filter")]
    [InlineData("?year=2026&page=-3", 2026, YearlyEarningsFilterValues.All, 1, TestDisplayName = "Negative page")]
    [InlineData("?year=2026&page=0", 2026, YearlyEarningsFilterValues.All, 1, TestDisplayName = "Page zero")]
    [InlineData("?year=2025&filter=leftOut&page=2", 2025, YearlyEarningsFilterValues.LeftOut, 2, TestDisplayName = "Known filter and page")]
    public void Load_ShouldAskForYearFilterAndPage_WhenAddressNamesThem(string query, int year, string filter, int page)
    {
        // Arrange
        _host.SetupPages(totalItems: 60, Row());

        // Act
        var cut = _host.Render(query);

        // Assert
        cut.WaitForAssertion(() => _host.ListCalls.ShouldNotBeEmpty());
        var (askedYear, askedFilter, askedPage, _) = _host.ListCalls[0];
        askedYear.ShouldBe(year);
        askedFilter.ShouldBe(filter);
        askedPage.ShouldBe(page);
    }

    [Theory(DisplayName = "A year outside 2000 to 2100 should say there is no such year, link to the current one and call nothing")]
    [InlineData(1999, TestDisplayName = "Before 2000")]
    [InlineData(2101, TestDisplayName = "After 2100")]
    public void Load_ShouldSayNoSuchYear_WhenYearIsOutOfRange(int year)
    {
        // Arrange
        var text = year.ToString(CultureInfo.InvariantCulture);

        // Act
        var cut = _host.Render("?year=" + text);

        // Assert
        cut.Find(".earn-state[role=status] p").TextContent.ShouldBe("There is no tax year " + text + ".");
        var link = cut.Find(".earn-state a");
        link.TextContent.ShouldBe("Go to the current year");
        link.GetAttribute("href").ShouldBe("/management/tax/earnings");
        cut.FindAll(YearPicker).ShouldBeEmpty();
        cut.FindAll(Pill).ShouldBeEmpty();
        cut.FindAll(HeaderLine).ShouldBeEmpty();
        _host.Api.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "A year in the address that the API does not list should be added to the picker in order")]
    public void Picker_ShouldAddAddressYear_WhenNotListed()
    {
        // Arrange
        _host.SetupYears(
            TaxYearResponseFactory.Create(year: 2026, isCurrent: true),
            TaxYearResponseFactory.Create(year: 2024, noThreshold: true, isCurrent: false));

        // Act
        var cut = _host.Render("?year=2025");

        // Assert
        cut.WaitForAssertion(() => _host.ListCalls.ShouldNotBeEmpty());
        cut.FindAll(YearPicker + " option").Select(option => option.TextContent).ShouldBe(["2026 (current)", "2025", "2024"]);
        _host.ListCalls[0].Year.ShouldBe(2025);
    }

    [Fact(DisplayName = "With no year in the address the page should use the year the API marks current and leave the address alone")]
    public void Load_ShouldUseCurrentYear_WhenAnotherYearIsNewest()
    {
        // Arrange
        _host.SetupYears(
            TaxYearResponseFactory.Create(year: 2027, noThreshold: true, isCurrent: false),
            TaxYearResponseFactory.Create(year: 2026, isCurrent: true),
            TaxYearResponseFactory.Create(year: 2025, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false));

        // Act
        var cut = _host.Render();

        // Assert
        cut.WaitForAssertion(() => _host.ListCalls.ShouldNotBeEmpty());
        _host.ListCalls[0].Year.ShouldBe(2026);
        _host.ReadinessCalls.ShouldHaveSingleItem().Year.ShouldBe(2026);
        _host.Navigation.Uri.ShouldEndWith("/management/tax/earnings");
    }

    [Fact(DisplayName = "With no year in the address, failed years should offer to try again and then load the current year")]
    public async Task Load_ShouldOfferRetry_WhenYearsFailWithNoYear()
    {
        // Arrange
        _host.SetupYearAnswers(
            _host.Responses.Failed<CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(new CollectionResponse<TaxYearResponse> { Items = [TaxYearResponseFactory.Create()] }));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Find(".earn-state[role=alert] p").TextContent.ShouldBe("The tax years could not be loaded."));
        _host.ListCalls.ShouldBeEmpty();

        // Act
        await cut.Find(".earn-state[role=alert] button").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldHaveSingleItem().Year.ShouldBe(2026));
        cut.FindAll(".earn-state").ShouldBeEmpty();
    }

    [Theory(DisplayName = "With no year in the address and none current, the page should say so")]
    [InlineData(0, TestDisplayName = "No years")]
    [InlineData(2, TestDisplayName = "Years, none current")]
    public void Load_ShouldSayNoCurrentYear_WhenNoneIsCurrent(int count)
    {
        // Arrange
        _host.SetupYears([.. Enumerable.Range(0, count).Select(i => TaxYearResponseFactory.Create(year: 2026 - i, isCurrent: false))]);

        // Act
        var cut = _host.Render();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".earn-state[role=alert] p").TextContent.ShouldBe("The current tax year could not be found."));
        _host.ListCalls.ShouldBeEmpty();
    }

    [Fact(DisplayName = "With a year in the address, failed years should leave only that year in a disabled picker and still load the list")]
    public void Picker_ShouldShowOnlyAddressYear_WhenYearsFail()
    {
        // Arrange
        _host.SetupYearAnswers(_host.Responses.Failed<CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError));
        _host.SetupRows(Row("Adams, Amy"));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(RowButton).Count.ShouldBe(1));
        var picker = cut.Find(YearPicker);
        picker.HasAttribute("disabled").ShouldBeTrue();
        picker.QuerySelectorAll("option").Select(option => option.TextContent).ShouldBe(["2026"]);
    }

    [Fact(DisplayName = "With a year in the address, failed years should offer to reload them and then enable the picker")]
    public async Task Picker_ShouldReloadYears_WhenYearsFailWithAYear()
    {
        // Arrange
        _host.SetupYearAnswers(
            _host.Responses.Failed<CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(new CollectionResponse<TaxYearResponse>
            {
                Items = [TaxYearResponseFactory.Create(year: 2026, isCurrent: true)]
            }));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(YearPicker).HasAttribute("disabled").ShouldBeTrue());

        // Act
        await cut.FindAll("button").Single(button => button.TextContent == "Reload years").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(YearPicker).HasAttribute("disabled").ShouldBeFalse());
        cut.FindAll("button").ShouldNotContain(button => button.TextContent == "Reload years");
    }

    [Fact(DisplayName = "A page past the end should be replaced by the last page, keeping the year and filter")]
    public void Load_ShouldReplaceWithLastPage_WhenPageIsPastTheEnd()
    {
        // Arrange
        var past = _host.Responses.Ok(PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([], totalItems: 30, pageNumber: 9));
        var last = _host.Responses.Ok(PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([Row()], totalItems: 30, pageNumber: 2));
        _host.SetupLists((_, _, page) => Task.FromResult(page == 9 ? past : last));

        // Act
        var cut = _host.Render("?year=2026&filter=atOrOver&page=9");

        // Assert
        cut.WaitForAssertion(() => _host.ListCalls.Select(call => call.Page).ShouldBe([9, 2]));
        _host.Navigation.Uri.ShouldEndWith("/management/tax/earnings?year=2026&filter=atOrOver&page=2");
        _host.History.ShouldContain(entry =>
            entry.Uri.EndsWith("?year=2026&filter=atOrOver&page=2", StringComparison.Ordinal) && entry.Options.ReplaceHistoryEntry);
    }

    [Fact(DisplayName = "A late past-the-end answer should not pull the person back after they have left the page")]
    public async Task Leave_ShouldNotNavigate_WhenListAnswersAfterLeaving()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>>();
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.SetupLists((_, _, _) => pending.Task);
#pragma warning restore VSTHRD003
        var cut = _host.Render("?year=2026&page=9");
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldHaveSingleItem());
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo("/management"));

        // Act
        await cut.InvokeAsync(() => pending.SetResult(_host.Responses.Ok(
            PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([], totalItems: 30, pageNumber: 9))));
        await cut.InvokeAsync(() => { }); // the page's continuation is queued on the renderer before this

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management");
        _host.History.ShouldNotContain(entry => entry.Options.ReplaceHistoryEntry);
        _host.ListCalls.ShouldHaveSingleItem();
    }

    // ---- Controls that write the address ----

    [Fact(DisplayName = "Picking a year should write it to the address, keep the filter and go back to page one")]
    public async Task Picker_ShouldWriteYearToAddress_WhenChanged()
    {
        // Arrange
        _host.SetupPages(totalItems: 100, Row());
        var cut = _host.Render("?year=2026&filter=leftOut&page=3");
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldNotBeEmpty());

        // Act
        await cut.Find(YearPicker).ChangeAsync(new ChangeEventArgs { Value = "2025" });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/tax/earnings?year=2025&filter=leftOut");
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Year.ShouldBe(2025));
        _host.ListCalls[^1].Filter.ShouldBe(YearlyEarningsFilterValues.LeftOut);
        _host.ListCalls[^1].Page.ShouldBe(1);
    }

    [Theory(DisplayName = "Picking a filter should write it to the address with the resolved year and go back to page one")]
    [InlineData("?year=2025&page=3", YearlyEarningsFilterValues.AtOrOverNoSsn, "?year=2025&filter=atOrOverNoSsn", TestDisplayName = "From a later page")]
    [InlineData("", YearlyEarningsFilterValues.AtOrOver, "?year=2026&filter=atOrOver", TestDisplayName = "From no year: the current year is written")]
    [InlineData("?year=2026&filter=leftOut&page=2", YearlyEarningsFilterValues.All, "?year=2026", TestDisplayName = "Back to all: the filter is left out")]
    public async Task Filter_ShouldWriteFilterToAddress_WhenChanged(string start, string filter, string expected)
    {
        // Arrange
        _host.SetupPages(totalItems: 100, Row());
        var cut = _host.Render(start);
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldNotBeEmpty());

        // Act
        await cut.Find(FilterSelect).ChangeAsync(new ChangeEventArgs { Value = filter });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/tax/earnings" + expected);
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Filter.ShouldBe(filter));
        _host.ListCalls[^1].Page.ShouldBe(1);
    }

    [Fact(DisplayName = "The pager should link to the pages around this one, keeping the year and filter")]
    public void Pager_ShouldLinkWithYearAndFilter_WhenThereAreMorePages()
    {
        // Arrange
        _host.SetupPages(totalItems: 60, Row());

        // Act
        var cut = _host.Render("?year=2026&filter=atOrOver&page=2");

        // Assert
        cut.WaitForAssertion(() => cut.Find("nav.mgmt-pager[aria-label='Earnings pages']"));
        cut.FindAll("nav.mgmt-pager a").Select(link => link.GetAttribute("href")).ShouldBe(
        [
            "/management/tax/earnings?year=2026&filter=atOrOver",
            "/management/tax/earnings?year=2026&filter=atOrOver&page=3",
        ]);
    }

    // ---- Header (the folded-in summary) ----

    [Theory(DisplayName = "The header should count the bowlers at or over the threshold and those with no SSN")]
    [InlineData(18, 4, 2000, "18 bowlers at or over the $2,000.00 threshold, 4 with no SSN on file", TestDisplayName = "Several")]
    [InlineData(1, 1, 600, "1 bowler at or over the $600.00 threshold, 1 with no SSN on file", TestDisplayName = "One")]
    [InlineData(1250, 1001, 600, "1,250 bowlers at or over the $600.00 threshold, 1,001 with no SSN on file", TestDisplayName = "Thousands")]
    public void Header_ShouldDescribeYear_WhenFiguresLoad(int atOrOver, int withoutSsn, int threshold, string expected)
    {
        // Arrange
        _host.SetupSummary(TaxYearDetailResponseFactory.Create(
            year: 2026, thresholdAmount: threshold, earnerCount: 2_000, atOrOverCount: atOrOver, atOrOverWithoutSsnCount: withoutSsn));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.Find(HeaderLine).TextContent.ShouldBe(expected));
    }

    [Fact(DisplayName = "A year with no threshold should say so in the header")]
    public void Header_ShouldSayNoThreshold_WhenYearHasNone()
    {
        // Arrange
        _host.SetupSummary(TaxYearDetailResponseFactory.Create(year: 2026, noThreshold: true, atOrOverCount: 0, atOrOverWithoutSsnCount: 0));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.Find(HeaderLine).TextContent.ShouldBe("No threshold set for 2026"));
    }

    [Fact(DisplayName = "Failed figures should say so in the header, keep the list, and reload on Reload figures")]
    public async Task Header_ShouldOfferReload_WhenFiguresFail()
    {
        // Arrange
        _host.SetupSummary(2026,
            _host.Responses.Failed<TaxYearDetailResponse>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(TaxYearDetailResponseFactory.Create(year: 2026)));
        _host.SetupRows(Row("Adams, Amy"));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(HeaderLine).TextContent.ShouldBe("The figures for 2026 did not load."));
        cut.FindAll(RowButton).Count.ShouldBe(1);
        cut.Find(FilterSelect + " option").TextContent.ShouldBe("All with earnings");

        // Act
        await ClickAsync(cut, "Reload figures");

        // Assert
        await cut.WaitForAssertionAsync(() =>
            cut.Find(HeaderLine).TextContent.ShouldBe("18 bowlers at or over the $2,000.00 threshold, 4 with no SSN on file"));
        _host.SummaryCalls.ShouldBe([2026, 2026]);
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == "Reload figures");
    }

    [Fact(DisplayName = "Filter labels should carry the year's counts")]
    public void Filter_ShouldLabelWithCounts_WhenFiguresLoad()
    {
        // Arrange
        _host.SetupSummary(TaxYearDetailResponseFactory.Create(
            year: 2026, earnerCount: 1_250, atOrOverCount: 18, atOrOverWithoutSsnCount: 4, leftOutCount: 2));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.Find(FilterSelect + " option").TextContent.ShouldBe("All with earnings (1,250)"));
        var options = cut.FindAll(FilterSelect + " option");
        options.Select(option => option.TextContent).ShouldBe(
            ["All with earnings (1,250)", "At or over threshold (18)", "At or over, no SSN (4)", "Left out (2)"]);
        options.Select(option => option.GetAttribute("value")).ShouldBe(
        [
            YearlyEarningsFilterValues.All, YearlyEarningsFilterValues.AtOrOver,
            YearlyEarningsFilterValues.AtOrOverNoSsn, YearlyEarningsFilterValues.LeftOut,
        ]);
    }

    // ---- Page furniture ----

    [Fact(DisplayName = "The page should have its title, heading, policy, help doc and a phone-ready table")]
    public void Render_ShouldNameParts_WhenShown()
    {
        // Arrange
        _host.SetupRows(Row());

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.Find("table"));
        var title = cut.FindComponent<PageTitle>().Instance.ChildContent!;
        _host.Ctx.Render(title).Markup.Trim().ShouldBe("1099 Earnings - BowlNEBA");
        cut.Find("h1").TextContent.ShouldBe("1099 Earnings");
        cut.FindComponent<ManagementPageHeader>().Instance.HelpDocName.ShouldBe("1099-earnings");
        cut.Find("table").ClassList.ShouldContain("neba-data-table");
        cut.FindAll("table thead th").Select(header => header.TextContent).ShouldBe(
            ["Bowler", "Total", "SSN on file", "Threshold", "Tournament prize money", "Series payouts"]);
        typeof(YearlyEarnings)
            .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
            .ShouldHaveSingleItem().Policy.ShouldBe(TaxEarningsModule.Policy);
    }
}