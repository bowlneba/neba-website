using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

using Refit;

using static Neba.Website.Tests.Management.TaxReporting.Earnings.TaxEarningsHost;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

/// <summary>Readiness as the page runs it: its own load, its own retry, and the pill that opens the panel.</summary>
[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsReadinessTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "A readiness check that never finishes should not hold up the list, which shows as soon as it answers")]
    public async Task Readiness_ShouldNotHoldUpList_WhenItNeverFinishes()
    {
        // Arrange
        var never = new TaskCompletionSource<IApiResponse<TaxYearReadinessResponse>>();
        #pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.SetupReadiness(_ => never.Task);
        #pragma warning restore VSTHRD003
        var list = new TaskCompletionSource<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>>();
        #pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.SetupLists((_, _, _) => list.Task);
        #pragma warning restore VSTHRD003
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldHaveSingleItem());

        // Act
        await cut.InvokeAsync(() => list.SetResult(_host.Responses.Ok(
            PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([Row("Adams, Amy")]))));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(RowButton).Count.ShouldBe(1));
        cut.Find(Pill + " .sr-only").TextContent.ShouldBe("Readiness is loading");
        cut.Find(HeaderLine).TextContent.ShouldStartWith("18 bowlers at or over");
    }

    [Fact(DisplayName = "A year change should cancel the old year's readiness call and ignore its late answer")]
    public async Task YearChange_ShouldIgnoreOldReadiness_WhenItAnswersLate()
    {
        // Arrange
        var late = new TaskCompletionSource<IApiResponse<TaxYearReadinessResponse>>();
        var ready2025 = _host.Responses.Ok(TaxYearReadinessResponseFactory.Create(year: 2025));
        _host.SetupReadiness(year => year == 2026 ? late.Task : Task.FromResult(ready2025));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => _host.ReadinessCalls.ShouldHaveSingleItem());
        await cut.Find(YearPicker).ChangeAsync(new ChangeEventArgs { Value = "2025" });
        await cut.WaitForAssertionAsync(() => cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Ready"));

        // Act
        await cut.InvokeAsync(() => late.SetResult(_host.Responses.Ok(NotReady(2026))));
        await cut.InvokeAsync(() => { });

        // Assert
        _host.ReadinessCalls[0].Year.ShouldBe(2026);
        _host.ReadinessCalls[0].Token.IsCancellationRequested.ShouldBeTrue();
        cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Ready");
        cut.Markup.ShouldNotContain("Not ready");
        cut.Markup.ShouldNotContain("Spring Open");
    }

    [Fact(DisplayName = "The pill should open and close the readiness panel it names")]
    public async Task Pill_ShouldToggleNamedPanel_WhenClicked()
    {
        // Arrange
        _host.SetupReadiness(_host.Responses.Ok(NotReady(2026)));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Not ready: 1 check"));
        cut.Find("#tax-readiness").HasAttribute("hidden").ShouldBeTrue();
        cut.Find(Pill).GetAttribute("aria-controls").ShouldBe("tax-readiness");

        // Act
        await cut.Find(Pill).ClickAsync(new MouseEventArgs());

        // Assert
        cut.Find("#tax-readiness").HasAttribute("hidden").ShouldBeFalse();
        cut.Find(Pill).GetAttribute("aria-expanded").ShouldBe("true");
        cut.Find("#tax-readiness li.ready-check b").TextContent.ShouldBe("Spring Open");
    }

    [Fact(DisplayName = "Failed readiness should say so on the pill and load again from the panel's Try again")]
    public async Task Readiness_ShouldOfferRetry_WhenItFails()
    {
        // Arrange
        _host.SetupReadiness(
            _host.Responses.Failed<TaxYearReadinessResponse>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(TaxYearReadinessResponseFactory.Create(year: 2026)));
        _host.SetupRows(Row("Adams, Amy"));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Readiness did not load"));
        cut.FindAll(RowButton).Count.ShouldBe(1);
        await cut.Find(Pill).ClickAsync(new MouseEventArgs());

        // Act
        await cut.Find("#tax-readiness .ready-failed button").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Ready"));
        _host.ReadinessCalls.Count.ShouldBe(2);
        cut.Find("#tax-readiness .ready-title b").TextContent.ShouldBe("2026 is ready to file");
    }
}
