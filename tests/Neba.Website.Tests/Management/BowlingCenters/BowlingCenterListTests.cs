using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.Website.Server.Components;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.BowlingCenters;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;

namespace Neba.Website.Tests.Management.BowlingCenters;

[UnitTest]
[Component("Website.Management.BowlingCenters")]
public sealed class BowlingCenterListTests : IDisposable
{
    private readonly CenterListHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "The grid should show name, city, state and status, with the name linking to the record")]
    public async Task Grid_ShouldShowColumns_WhenLoaded()
    {
        // Arrange
        _host.SetupRows(BowlingCenterRecordSummaryResponseFactory.Create(certificationNumber: "701", name: "Alpha Lanes"));

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("tbody tr").Count.ShouldBe(1));
        cut.Find("table").ClassList.ShouldContain("neba-data-table");
        cut.Find("table").ClassList.ShouldContain("neba-table");
        cut.FindAll("th").Select(header => header.TextContent.Trim()).ShouldBe(["Name", "City", "State", "Status"]);
        cut.Find("tbody a").GetAttribute("href").ShouldBe("/management/bowling-centers/701");
    }

    [Theory(DisplayName = "Status should show as text, with a Closed tag by the name of a closed center only")]
    [InlineData("Open", 0, TestDisplayName = "Open")]
    [InlineData("Closed", 1, TestDisplayName = "Closed")]
    [InlineData("Uncertified", 0, TestDisplayName = "Uncertified")]
    public async Task Grid_ShouldShowStatus_WhenLoaded(string status, int tags)
    {
        // Arrange
        _host.SetupRows(BowlingCenterRecordSummaryResponseFactory.Create(status: BowlingCenterStatus.FromName(status)));

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("tbody tr").Count.ShouldBe(1));
        cut.FindAll("tbody td")[3].TextContent.Trim().ShouldBe(status);
        cut.FindAll(".centers-tag").Count.ShouldBe(tags);
    }

    [Fact(DisplayName = "The page in the address should be asked for, and the pager should keep it")]
    public async Task Load_ShouldAskForPage_WhenAddressNamesIt()
    {
        // Arrange
        var page = _host.Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>(
            [BowlingCenterRecordSummaryResponseFactory.Create()], totalItems: 80, pageNumber: 2));
        _host.SetupLists((_, _) => Task.FromResult(page));

        // Act
        var cut = _host.Render("?page=2");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("tbody tr").Count.ShouldBe(1));
        _host.ListCalls[0].Page.ShouldBe(2);
        cut.Find(".centers-pager").InnerHtml.ShouldContain("page=3");
        cut.Find(".centers-range").TextContent.ShouldBe("26–50 of 80");
    }

    [Fact(DisplayName = "A page past the end should go to the last page")]
    public async Task Load_ShouldGoToLastPage_WhenPageIsPastTheEnd()
    {
        // Arrange
        var past = _host.Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>([], totalItems: 30, pageNumber: 9));
        var last = _host.Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>(
            [BowlingCenterRecordSummaryResponseFactory.Create()], totalItems: 30, pageNumber: 2));
        _host.SetupLists((_, page) => Task.FromResult(page == 9 ? past : last));

        // Act
        var cut = _host.Render("?page=9");

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Navigation.Uri.ShouldEndWith("page=2"));
        _host.ListCalls.Select(call => call.Page).ShouldBe([9, 2]);
    }

    [Fact(DisplayName = "A search should start at page one and stay out of the address")]
    public async Task Search_ShouldStartAtPageOne_WhenTyped()
    {
        // Arrange
        var page = _host.Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>(
            [BowlingCenterRecordSummaryResponseFactory.Create()], totalItems: 80, pageNumber: 2));
        _host.SetupLists((_, _) => Task.FromResult(page));
        var cut = _host.Render("?page=2");

        // Act
        await cut.Find("input[type=search]").InputAsync(new ChangeEventArgs { Value = " Zed " });

        // Assert
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Search.ShouldBe("Zed"));
        _host.ListCalls[^1].Page.ShouldBe(1);
        _host.Navigation.Uri.ShouldEndWith(BowlingCentersModule.Route);
    }

    [Fact(DisplayName = "A search that fires after the person left the page should not pull them back")]
    public async Task Search_ShouldNotNavigate_WhenPersonLeft()
    {
        // Arrange
        var page = _host.Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>(
            [BowlingCenterRecordSummaryResponseFactory.Create()], totalItems: 80, pageNumber: 2));
        _host.SetupLists((_, _) => Task.FromResult(page));
        var cut = _host.Render("?page=2");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo("/management/bowlers/addresses"));

        // Act
        await cut.Find("input[type=search]").InputAsync(new ChangeEventArgs { Value = "Zed" });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/bowlers/addresses");
    }

    [Fact(DisplayName = "The search box should stop at the longest search the API takes")]
    public void Search_ShouldLimitLength()
    {
        // Arrange
        _host.SetupRows(BowlingCenterRecordSummaryResponseFactory.Create());

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find("input[type=search]").GetAttribute("maxlength").ShouldBe("100");
    }

    [Fact(DisplayName = "A newer search should cancel the older one")]
    public async Task Search_ShouldCancelOlderCall_WhenNewerSearchRuns()
    {
        // Arrange
        var slow = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlingCenterRecordSummaryResponse>>>();
        var fast = _host.Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>(
            [BowlingCenterRecordSummaryResponseFactory.Create(name: "Current Lanes")]));
        _host.SetupLists((search, _) => search == "old" ? slow.Task : Task.FromResult(fast));
        var cut = _host.Render();
        var older = cut.Find("input[type=search]").InputAsync(new ChangeEventArgs { Value = "old" });

        // Act
        await cut.Find("input[type=search]").InputAsync(new ChangeEventArgs { Value = "new" });
        slow.SetResult(_host.Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>(
            [BowlingCenterRecordSummaryResponseFactory.Create(name: "Stale Lanes")])));
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        await older;
#pragma warning restore VSTHRD003

        // Assert
        _host.ListCalls.Single(call => call.Search == "old").Token.IsCancellationRequested.ShouldBeTrue();
        cut.Markup.ShouldContain("Current Lanes");
        cut.Markup.ShouldNotContain("Stale Lanes");
    }

    [Fact(DisplayName = "An empty list should say no centers match")]
    public async Task Load_ShouldSayNoMatch_WhenEmpty()
    {
        // Arrange
        _host.SetupRows();

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".centers-empty").TextContent.Trim().ShouldBe("No bowling centers match."));
    }

    [Fact(DisplayName = "A failed list should offer to try again, in fixed words")]
    public async Task Load_ShouldOfferRetry_WhenItFails()
    {
        // Arrange
        var queue = new Queue<IApiResponse<PaginationResponse<BowlingCenterRecordSummaryResponse>>>(
        [
            _host.Responses.Failed<PaginationResponse<BowlingCenterRecordSummaryResponse>>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>(
                [BowlingCenterRecordSummaryResponseFactory.Create()])),
        ]);
        _host.SetupLists((_, _) => Task.FromResult(queue.Dequeue()));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Find("[role=alert] h2").TextContent.ShouldBe("Bowling centers could not be loaded"));

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("tbody tr").Count.ShouldBe(1));
    }

    [Fact(DisplayName = "Leaving the page should not load or pull the person back")]
    public async Task Leave_ShouldDoNothing_WhenPageStillHearsTheNewAddress()
    {
        // Arrange
        _host.SetupRows(BowlingCenterRecordSummaryResponseFactory.Create());
        var cut = _host.Render("?page=1");
        await cut.WaitForAssertionAsync(() => cut.FindAll("tbody tr").Count.ShouldBe(1));
        var calls = _host.ListCalls.Count;

        // Act
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo("/management/bowling-centers/701?page=3"));

        // Assert
        _host.ListCalls.Count.ShouldBe(calls);
    }

    [Fact(DisplayName = "A late answer past the last page should not pull a person who left back")]
    public async Task Load_ShouldNotNavigate_WhenPersonLeftBeforePastEndAnswer()
    {
        // Arrange
        var past = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlingCenterRecordSummaryResponse>>>();
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.SetupLists((_, _) => past.Task);
#pragma warning restore VSTHRD003
        var cut = _host.Render("?page=9");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo("/management/bowling-centers/701"));

        // Act
        await cut.InvokeAsync(() => past.SetResult(
            _host.Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>([], totalItems: 30, pageNumber: 9))));

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/bowling-centers/701");
    }

    [Fact(DisplayName = "The grid should have its title, help and the module policy, and no unsaved-changes guard")]
    public void Render_ShouldNameParts_WhenShown()
    {
        // Arrange
        _host.SetupRows();

        // Act
        var cut = _host.Render();

        // Assert
        _host.Ctx.Render(cut.FindComponent<PageTitle>().Instance.ChildContent!).Markup.Trim().ShouldBe("Bowling Centers - BowlNEBA");
        cut.FindComponent<ManagementPageHeader>().Instance.HelpDocName.ShouldBe("verify-bowling-center-address");
        cut.FindComponents<DirtyFormGuard>().ShouldBeEmpty();
        typeof(BowlingCenterList)
            .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
            .ShouldHaveSingleItem().Policy.ShouldBe(BowlingCentersModule.Policy);
    }
}