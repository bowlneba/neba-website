using System.Globalization;
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Pay;

using Refit;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayPageLoadTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "With no year in the address the page should read pay and the entry count for the default year")]
    public void Render_ShouldLoadDefaultYear_WhenNoYearGiven()
    {
        // Arrange
        // Act
        _host.Render(query: "");

        // Assert
        _host.PayCalls.ShouldBe([2026, 2025]);
        _host.CountCalls.ShouldBe([2026]);
    }

    [Theory(DisplayName = "January to April Eastern should open the year just ended")]
    [InlineData("2028-01-01T04:59:00Z", 2027, TestDisplayName = "Still December Eastern")]
    [InlineData("2028-04-15T15:00:00Z", 2027, TestDisplayName = "April")]
    [InlineData("2028-05-01T03:59:00Z", 2027, TestDisplayName = "Still April Eastern")]
    [InlineData("2028-05-01T04:00:00Z", 2028, TestDisplayName = "May")]
    public void Render_ShouldFollowEasternMonth_WhenNoYearGiven(string utc, int expected)
    {
        // Arrange
        _host.Time.SetUtcNow(DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture));

        // Act
        _host.Render(query: "");

        // Assert
        _host.PayCalls.ShouldBe([expected, expected - 1]);
    }

    [Fact(DisplayName = "A year outside the tax years should say so and ask the API nothing")]
    public void Render_ShouldRefuseYear_WhenOutOfRange()
    {
        // Arrange
        // Act
        var cut = _host.Render("?year=1999");

        // Assert
        Text(cut).ShouldContain("There is no tax year 1999.");
        cut.Find("a[href='/management/tax/pay']").ShouldNotBeNull();
        cut.FindAll(YearPicker).ShouldBeEmpty();
        _host.Api.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "While the address belongs to another page nothing should load")]
    public void Render_ShouldLoadNothing_WhenAddressIsAnotherPage()
    {
        // Arrange
        // Act
        _host.RenderAt("/management/tax/earnings");

        // Assert
        _host.Api.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A page that loads should show pay, the entry count total and the status")]
    public void Render_ShouldShowPayCountAndStatus_WhenLoaded()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m), Payee(Tri, TriName, 3_150m))));

        // Act
        var cut = _host.Render();

        // Assert
        RowNames(cut).ShouldBe([PatName, TriName]);
        CountTable(cut).QuerySelector("tfoot")!.TextContent.ShouldContain("100");
        HeaderText(cut).ShouldContain("In progress");
    }

    [Fact(DisplayName = "When pay fails to load the page should say so and still show the entry count")]
    public void Render_ShouldKeepCount_WhenPayFails()
    {
        // Arrange
        _host.SetupPay(Year, _host.Responses.Failed<TaxPayResponse>(HttpStatusCode.InternalServerError));

        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("The pay page did not load");
        Alerts(cut).ShouldHaveSingleItem();
        CountTable(cut).QuerySelector("tfoot")!.TextContent.ShouldContain("100");
        HasPeopleTable(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the entry count fails to load the page should say so and still show pay")]
    public void Render_ShouldKeepPay_WhenCountFails()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))));
        _host.SetupCount(Year, _host.Responses.Failed<TaxPayEntryCountResponse>(HttpStatusCode.InternalServerError));

        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("The entry count did not load");
        Alerts(cut).ShouldHaveSingleItem();
        RowNames(cut).ShouldBe([PatName]);
    }

    [Fact(DisplayName = "When the years fail to load the picker should be off and the page should still work")]
    public void Render_ShouldKeepPageWorking_WhenYearsFail()
    {
        // Arrange
        _host.Api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<Neba.Api.Contracts.CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError));
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))));

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find(YearPicker).HasAttribute("disabled").ShouldBeTrue();
        RowNames(cut).ShouldBe([PatName]);
        CountTable(cut).ShouldNotBeNull();
    }

    [Fact(DisplayName = "Try again on the pay panel should read pay alone")]
    public async Task TryAgain_ShouldReloadPayOnly_WhenPayFailed()
    {
        // Arrange
        _host.SetupPay(
            Year,
            _host.Responses.Failed<TaxPayResponse>(HttpStatusCode.InternalServerError),
            _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))));
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        RowNames(cut).ShouldBe([PatName]);
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.ShouldBe([Year]);
    }

    [Theory(DisplayName = "Any refusal of the pay load should show the try-again panel and never the status")]
    [InlineData(HttpStatusCode.BadRequest, TestDisplayName = "400")]
    [InlineData(HttpStatusCode.Forbidden, TestDisplayName = "403")]
    [InlineData(HttpStatusCode.InternalServerError, TestDisplayName = "500")]
    public void Render_ShouldShowTryAgain_WhenPayIsRefused(HttpStatusCode status)
    {
        // Arrange
        _host.SetupPay(Year, _host.Responses.Failed<TaxPayResponse>(status));

        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("The pay page did not load");
        Text(cut).ShouldNotContain(((int)status).ToString(CultureInfo.InvariantCulture));
        cut.FindAll("button").ShouldContain(button => button.TextContent.Trim() == "Try again");
    }

    [Fact(DisplayName = "A slow entry count should not hold up the payee list")]
    public async Task Render_ShouldShowPay_WhileCountIsSlow()
    {
        // Arrange
        var count = new TaskCompletionSource<IApiResponse<TaxPayEntryCountResponse>>();
#pragma warning disable VSTHRD003 // The test completes this task itself.
        _host.SetupCount(Year, () => count.Task);
#pragma warning restore VSTHRD003
        _host.SetupPay(Year, _host.Ok(PayOf(Payee(Pat, PatName, 4_800m))));

        // Act
        var cut = _host.Render();
        var rowsWhileWaiting = RowNames(cut);
        var tableWhileWaiting = cut.FindAll("table").Any(table => table.QuerySelector("thead th")?.TextContent.Trim() == "Ended");
        await cut.InvokeAsync(() => count.SetResult(_host.Ok(Count(Line("Spring Open", 40)))));

        // Assert
        rowsWhileWaiting.ShouldBe([PatName]);
        tableWhileWaiting.ShouldBeFalse();
        await cut.WaitForAssertionAsync(() => CountTable(cut).QuerySelector("tfoot")!.TextContent.ShouldContain("40"));
    }

    [Fact(DisplayName = "An in-progress year should show its status and the threshold")]
    public void Header_ShouldShowInProgressAndThreshold()
    {
        // Arrange
        // Act
        var cut = _host.Render();

        // Assert
        HeaderText(cut).ShouldContain("Pay for work in 2026. Threshold $2,000.00.");
        HeaderText(cut).ShouldContain("In progress");
    }

    [Fact(DisplayName = "A completed year should show Complete in the header")]
    public void Header_ShouldShowComplete_WhenYearIsComplete()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Completed(Payee(Pat, PatName, 4_800m))));

        // Act
        var cut = _host.Render();

        // Assert
        HeaderText(cut).ShouldContain("Complete");
        HeaderText(cut).ShouldNotContain("In progress");
    }

    [Fact(DisplayName = "A year with no threshold should say so in the header")]
    public void Header_ShouldSayNoThreshold_WhenNoneIsSet()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(TaxPayResponseFactory.Create(year: Year, noThreshold: true)));

        // Act
        var cut = _host.Render();

        // Assert
        HeaderText(cut).ShouldContain("No threshold set for 2026");
        HeaderText(cut).ShouldNotContain("$");
    }

    [Fact(DisplayName = "A year with no pay should say so")]
    public void Render_ShouldSayNobody_WhenYearIsEmpty()
    {
        // Arrange
        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("Nobody has pay entered for 2026.");
        HasPeopleTable(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Picking another year should go to that year's address and keep nothing else")]
    public async Task Picker_ShouldNavigate_WhenYearChanges()
    {
        // Arrange
        var cut = _host.Render();

        // Act
        await cut.Find(YearPicker).ChangeAsync(new ChangeEventArgs { Value = "2025" });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/tax/pay?year=2025");
    }

    [Fact(DisplayName = "The picker should list the API's years and mark the current one")]
    public void Picker_ShouldListYears()
    {
        // Arrange
        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll(YearPicker + " option").Select(option => option.TextContent).ShouldBe(["2026 (current)", "2025"]);
    }

    [Fact(DisplayName = "Reload years should read the years again after they failed")]
    public async Task ReloadYears_ShouldReadYearsAgain()
    {
        // Arrange
        var reads = 0;
        _host.Api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                reads++;
                return _host.Responses.Failed<Neba.Api.Contracts.CollectionResponse<Neba.Api.Contracts.TaxReporting.ListTaxYears.TaxYearResponse>>(HttpStatusCode.InternalServerError);
            });
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, "Reload years");

        // Assert
        reads.ShouldBe(2);
    }
}