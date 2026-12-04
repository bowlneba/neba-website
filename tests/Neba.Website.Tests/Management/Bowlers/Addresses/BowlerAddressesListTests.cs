using System.Net;

using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.Website.Server.Components;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.Bowlers.Addresses;

using Refit;

using static Neba.Website.Tests.Management.Bowlers.Addresses.BowlerAddressesPageData;

namespace Neba.Website.Tests.Management.Bowlers.Addresses;

[UnitTest]
[Component("Website.Management.BowlerAddresses")]
public sealed class BowlerAddressesListTests : IDisposable
{
    private readonly BowlerAddressesHost _host = new();

    public BowlerAddressesListTests() => _host.SignInAsVerifier();

    public void Dispose() => _host.Dispose();

    [Theory(DisplayName = "The filter in the address should reach the API, and an unknown one should load unverified")]
    [InlineData("", "unverified", 1, TestDisplayName = "No query")]
    [InlineData("?filter=nonsense", "unverified", 1, TestDisplayName = "Unknown filter")]
    [InlineData("?filter=verified&page=1", "verified", 1, TestDisplayName = "Known filter")]
    [InlineData("?filter=all&page=-3", "all", 1, TestDisplayName = "Nonsense page")]
    public void Load_ShouldAskForFilterAndPage_WhenAddressNamesThem(string query, string filter, int page)
    {
        // Arrange
        _host.SetupAll(Row());

        // Act
        var cut = _host.Render(query);

        // Assert
        cut.WaitForAssertion(() => _host.ListCalls.ShouldNotBeEmpty());
        _host.ListCalls[0].Filter.ShouldBe(filter);
        _host.ListCalls[0].Page.ShouldBe(page);
        _host.ListCalls[0].Search.ShouldBeNull();
    }

    [Fact(DisplayName = "A page past the end should go to the last page")]
    public void Load_ShouldGoToLastPage_WhenPageIsPastTheEnd()
    {
        // Arrange
        var row = Row();
        _host.SetupBowler(Unverified(row));
        var past = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([], totalItems: 30, pageNumber: 9));
        var last = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([row], totalItems: 30, pageNumber: 2));
        _host.SetupLists((_, _, page) => Task.FromResult(page == 9 ? past : last));

        // Act
        var cut = _host.Render("?filter=unverified&page=9");

        // Assert
        cut.WaitForAssertion(() => _host.Navigation.Uri.ShouldContain("page=2"));
        _host.ListCalls.Select(call => call.Page).ShouldBe([9, 2]);
    }

    [Fact(DisplayName = "With no bowler in the address the first row should open and be written to the address")]
    public void Load_ShouldOpenFirstRow_WhenAddressNamesNoBowler()
    {
        // Arrange
        var first = Row("Adams, Amy");
        _host.SetupAll(first, Row("Baker, Bo"));

        // Act
        var cut = _host.Render();

        // Assert
        cut.WaitForAssertion(() => cut.Find("h2").TextContent.ShouldBe("Adams, Amy"));
        _host.Navigation.Uri.ShouldEndWith("filter=unverified&bowler=" + first.BowlerId);
    }

    [Fact(DisplayName = "An address that has left the page should not be pulled back to the first row")]
    public async Task Leave_ShouldStayAway_WhenPageStillHearsTheNewAddress()
    {
        // Arrange
        var row = Row();
        _host.SetupAll(row);
        var cut = _host.Render(Query(row.BowlerId));
        await cut.WaitForAssertionAsync(() => cut.Find("h2").ShouldNotBeNull());

        // Act: the page stays alive for a moment after the portal has moved on.
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo("/management"));

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management");
    }

    [Fact(DisplayName = "A bowler named in the address should open even when not on the page")]
    public void Load_ShouldOpenNamedBowler_WhenNotInList()
    {
        // Arrange
        var other = Row("Offpage, Ola");
        _host.SetupAll(Row());
        _host.SetupBowler(Unverified(other));

        // Act
        var cut = _host.Render(Query(other.BowlerId));

        // Assert
        cut.WaitForAssertion(() => cut.Find("h2").TextContent.ShouldBe("Offpage, Ola"));
        cut.FindAll("a.list-row[aria-current]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A row should show the name, the USBC ID for screen readers, and the place")]
    public void Row_ShouldShowParts_WhenBowlerHasThem()
    {
        // Arrange
        var withId = Row("Adams, Amy", "1234-5678");
        var bare = Row("Baker, Bo") with { City = null, Region = null };
        _host.SetupAll(withId, bare);

        // Act
        var cut = _host.Render(Query(withId.BowlerId));

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("a.list-row").Count.ShouldBe(2));
        var rows = cut.FindAll("a.list-row");
        rows[0].QuerySelector(".mgmt-usbc")!.TextContent.ShouldBe("USBC ID 1234-5678");
        rows[0].QuerySelector(".sr-only")!.TextContent.Trim().ShouldBe("USBC ID");
        rows[0].QuerySelector("em").ShouldBeNull();
        rows[0].TextContent.ShouldContain(withId.City + ", " + withId.Region);
        rows[1].QuerySelector(".mgmt-usbc").ShouldBeNull();
        rows[1].TextContent.ShouldContain("No city");
    }

    [Theory(DisplayName = "Only a row not sent to the software should say why")]
    [InlineData("Failed", true, "Sending failed", TestDisplayName = "Failed")]
    [InlineData("TooLong", true, "Too long for the software", TestDisplayName = "Too long")]
    [InlineData("ChangedInSoftware", true, "Changed in the software", TestDisplayName = "Changed")]
    [InlineData("Pending", true, "The send did not run", TestDisplayName = "Pending past cutoff")]
    [InlineData("Pending", false, null, TestDisplayName = "Pending, recent")]
    public void Row_ShouldShowReason_OnlyWhenNotSent(string status, bool isNotSent, string? reason)
    {
        // Arrange
        var row = Row() with { SoftwareSendStatus = status, IsNotSent = isNotSent };
        _host.SetupAll(row);

        // Act
        var cut = _host.Render(Query(row.BowlerId));

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("a.list-row").Count.ShouldBe(1));
        cut.Find("a.list-row").QuerySelector("small")?.TextContent.ShouldBe(reason);
    }

    [Fact(DisplayName = "Rows should be links that keep the filter and page, with only the open one current")]
    public void Row_ShouldLinkAndMarkCurrent_WhenOpen()
    {
        // Arrange
        var first = Row("Adams, Amy");
        var second = Row("Baker, Bo");
        _host.SetupAll(first, second);
        var page = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([first, second], totalItems: 40, pageNumber: 2));
        _host.SetupLists((_, _, _) => Task.FromResult(page));

        // Act
        var cut = _host.Render("?filter=all&page=2&bowler=" + second.BowlerId);

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("a.list-row").Count.ShouldBe(2));
        var rows = cut.FindAll("a.list-row");
        rows[0].GetAttribute("href").ShouldBe(BowlerAddressesModule.Href("all", 2, first.BowlerId));
        rows.Select(row => row.GetAttribute("aria-current")).ShouldBe([null, "true"]);
    }

    [Fact(DisplayName = "Filter labels should carry counts, and the header the unverified count")]
    public void Counts_ShouldLabelFilters_WhenTheyLoad()
    {
        // Arrange
        _host.SetupAll(Row());
        _host.SetupCounts(BowlerAddressCountsResponseFactory.Create(unverified: 1200, notSent: 0, all: 5000));

        // Act
        var cut = _host.Render();

        // Assert
        cut.WaitForAssertion(() => cut.Find("select[aria-label=Show] option").TextContent.ShouldBe("Unverified (1,200)"));
        var options = cut.FindAll("select[aria-label=Show] option").Select(option => option.TextContent).ToList();
        options.ShouldContain("Not sent to the software (0)");
        options.ShouldContain("All (5,000)");
        cut.Markup.ShouldContain("1,200 bowler addresses are not verified");
    }

    [Fact(DisplayName = "Without counts the filter labels should be plain")]
    public void Counts_ShouldLeaveLabelsPlain_WhenTheyFail()
    {
        // Arrange
        _host.SetupAll(Row());
        _host.SetupCounts(_host.Responses.Failed<BowlerAddressCountsResponse>(HttpStatusCode.InternalServerError));

        // Act
        var cut = _host.Render();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("a.list-row").Count.ShouldBe(1));
        cut.Find("select[aria-label=Show] option").TextContent.ShouldBe("Unverified");
        cut.Markup.ShouldNotContain("not verified</p>");
    }

    [Fact(DisplayName = "A search should reach the API from page one, keep the open bowler and stay out of the address")]
    public async Task Search_ShouldAskFromPageOne_WhenTyped()
    {
        // Arrange
        var row = Row();
        _host.SetupAll(row);
        var page = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([row], totalItems: 40, pageNumber: 2));
        _host.SetupLists((_, _, _) => Task.FromResult(page));
        var cut = _host.Render("?filter=unverified&page=2&bowler=" + row.BowlerId);
        await cut.WaitForAssertionAsync(() => cut.FindAll("a.list-row").Count.ShouldBe(1));

        // Act
        await cut.Find("input[type=search]").InputAsync(new ChangeEventArgs { Value = " Zed " });

        // Assert
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Search.ShouldBe("Zed"));
        _host.ListCalls[^1].Page.ShouldBe(1);
        _host.Navigation.Uri.ShouldContain("bowler=" + row.BowlerId);
        _host.Navigation.Uri.ShouldNotContain("Zed");
        _host.Navigation.Uri.ShouldNotContain("page=");
    }

    [Fact(DisplayName = "A newer search should cancel the older one and ignore its late answer")]
    public async Task Search_ShouldIgnoreOlderAnswer_WhenNewerSearchRuns()
    {
        // Arrange
        var row = Row("Current, Cal");
        _host.SetupAll(row);
        var slow = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        var fast = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([row]));
        _host.SetupLists((_, search, _) => search == "old" ? slow.Task : Task.FromResult(fast));
        var cut = _host.Render(Query(row.BowlerId));
        await cut.WaitForAssertionAsync(() => cut.FindAll("a.list-row").Count.ShouldBe(1));
        var older = cut.Find("input[type=search]").InputAsync(new ChangeEventArgs { Value = "old" });

        // Act
        await cut.Find("input[type=search]").InputAsync(new ChangeEventArgs { Value = "new" });
        slow.SetResult(_host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([Row("Stale, Stu")])));
        await older;

        // Assert
        _host.ListCalls.Single(call => call.Search == "old").Token.IsCancellationRequested.ShouldBeTrue();
        cut.Find("a.list-row").TextContent.ShouldContain("Current, Cal");
        cut.Markup.ShouldNotContain("Stale, Stu");
    }

    [Fact(DisplayName = "A filter change should open the first row of the new filter")]
    public async Task Filter_ShouldOpenFirstRowOfNewList_WhenChanged()
    {
        // Arrange
        var unverified = Row("Adams, Amy");
        var verified = Row("Zed, Zoe");
        _host.SetupAll(unverified, verified);
        var first = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([unverified]));
        var second = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([verified]));
        _host.SetupLists((filter, _, _) => Task.FromResult(filter == "verified" ? second : first));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Adams, Amy"));

        // Act
        await cut.Find("select[aria-label=Show]").ChangeAsync(new ChangeEventArgs { Value = "verified" });

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Zed, Zoe"));
        _host.Navigation.Uri.ShouldEndWith("filter=verified&bowler=" + verified.BowlerId);
    }

    [Theory(DisplayName = "An empty list should say nothing is waiting on a work list, and no match elsewhere")]
    [InlineData("unverified", "Nothing is waiting.", TestDisplayName = "Unverified")]
    [InlineData("notSent", "Nothing is waiting.", TestDisplayName = "Not sent")]
    [InlineData("verified", "No bowlers match.", TestDisplayName = "Verified")]
    public void Empty_ShouldSayWhy_WhenListHasNoRows(string filter, string text)
    {
        // Arrange
        _host.SetupRows();

        // Act
        var cut = _host.Render("?filter=" + filter);

        // Assert
        cut.WaitForAssertion(() => cut.Find(".list-rows").TextContent.Trim().ShouldBe(text));
        cut.Markup.ShouldContain("Pick a bowler from the list.");
    }

    [Fact(DisplayName = "A search with no result should say no bowlers match")]
    public async Task Empty_ShouldSayNoMatch_WhenSearchFindsNothing()
    {
        // Arrange
        _host.SetupRows();
        var cut = _host.Render();

        // Act
        await cut.Find("input[type=search]").InputAsync(new ChangeEventArgs { Value = "nobody" });

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".list-rows").TextContent.Trim().ShouldBe("No bowlers match."));
    }

    [Fact(DisplayName = "A failed list should offer to try again, in fixed words")]
    public async Task Load_ShouldOfferRetry_WhenListFails()
    {
        // Arrange
        var row = Row();
        _host.SetupBowler(Unverified(row));
        var failed = _host.Responses.Failed<PaginationResponse<BowlerAddressListItemResponse>>(HttpStatusCode.InternalServerError);
        var worked = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([row]));
        var queue = new Queue<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>([failed, worked]);
        _host.SetupLists((_, _, _) => Task.FromResult(queue.Dequeue()));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Find(".list-rows [role=alert] p").TextContent.ShouldBe("The bowlers could not be loaded."));

        // Act
        await cut.Find(".list-rows [role=alert] button").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("a.list-row").Count.ShouldBe(1));
    }

    [Fact(DisplayName = "The page should have its title, name its search and filter, and link its help")]
    public void Render_ShouldNameParts_WhenShown()
    {
        // Arrange
        _host.SetupAll(Row());

        // Act
        var cut = _host.Render();

        // Assert
        var title = cut.FindComponent<Microsoft.AspNetCore.Components.Web.PageTitle>().Instance.ChildContent!;
        _host.Ctx.Render(title).Markup.Trim().ShouldBe("Bowler Addresses - BowlNEBA");
        cut.Find("input[type=search]").GetAttribute("aria-label").ShouldBe("Search by name");
        cut.FindComponent<ManagementPageHeader>().Instance.HelpDocName.ShouldBe("verify-bowler-address");
        typeof(BowlerAddresses)
            .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
            .ShouldHaveSingleItem().Policy.ShouldBe(BowlerAddressesModule.Policy);
    }
}