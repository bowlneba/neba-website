#pragma warning disable VSTHRD003 // The tests own their completion sources and complete them themselves.

using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.TestFactory;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.Website.Server.Management.Bowlers.Addresses;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.Bowlers.Addresses.BowlerAddressesPageData;

namespace Neba.Website.Tests.Management.Bowlers.Addresses;

[UnitTest]
[Component("Website.Management.BowlerAddresses")]
public sealed class BowlerAddressesAfterSaveTests : IDisposable
{
    private const string Elsewhere = "/management/bowling-centers";

    private readonly BowlerAddressesHost _host = new();
    private readonly BowlerAddressListItemResponse _first = Row("Adams, Amy");
    private readonly BowlerAddressListItemResponse _second = Row("Baker, Bo");
    private readonly BowlerAddressListItemResponse _third = Row("Cole, Cy");

    public BowlerAddressesAfterSaveTests()
    {
        _host.SignInAsVerifier();
        _host.SetupAll(_first, _second, _third);
        _host.SetupRows(_first, _second);
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
    }

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "Leaving the page while a save finishes should not pull the person back")]
    public async Task Save_ShouldNotNavigate_WhenPersonLeftDuringSave()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
        _host.SetupSave(_first.BowlerId, () => pending.Task);
        var cut = await OpenWithPickedMatchAsync();
        var save = ClickAsync(cut, "Save");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(Elsewhere));
        await ClickAsync(cut, "Leave");

        // Act
        pending.SetResult(_host.Responses.Accepted());
        await save;

        // Assert
        _host.Navigation.Uri.ShouldEndWith(Elsewhere);
    }

    [Fact(DisplayName = "A save that answers after the person left the bowler and came back should keep the new typing")]
    public async Task Save_ShouldKeepNewTyping_WhenPersonCameBackDuringSave()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
        _host.SetupSave(_first.BowlerId, () => pending.Task);
        var cut = await OpenWithPickedMatchAsync();
        var save = ClickAsync(cut, "Save");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _second.BowlerId)));
        await ClickAsync(cut, "Leave");
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe(_second.BowlerName));
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _first.BowlerId)));
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe(_first.BowlerName));
        await cut.Find("input[id$=-street]").ChangeAsync(new ChangeEventArgs { Value = "12 New Street" });
        var uri = _host.Navigation.Uri;

        // Act
        await cut.InvokeAsync(() => pending.SetResult(_host.Responses.Accepted()));
        await save;

        // Assert
        _host.Navigation.Uri.ShouldBe(uri);
        cut.Find("input[id$=-street]").GetAttribute("value").ShouldBe("12 New Street");
        _host.Toasts.Current!.Title.ShouldBe("Address saved");
    }

    [Fact(DisplayName = "Changing the filter while a save finishes should load the new list and open its first bowler")]
    public async Task Save_ShouldOpenFirstOfNewList_WhenFilterChangedDuringSave()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
        _host.SetupSave(_first.BowlerId, () => pending.Task);
        var cut = await OpenWithPickedMatchAsync();
        var save = ClickAsync(cut, "Save");
        var verified = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        _host.SetupLists((_, _, _) => verified.Task);
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href("verified")));
        await ClickAsync(cut, "Leave");

        // Act
        await cut.InvokeAsync(() => pending.SetResult(_host.Responses.Accepted()));
        await cut.InvokeAsync(() => verified.SetResult(Page([_third])));
        await save;

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Cole, Cy"));
        _host.Navigation.Uri.ShouldContain("filter=verified");
    }

    [Fact(DisplayName = "A save should open the next bowler without waiting for the counts")]
    public async Task Save_ShouldOpenNextBowler_WhileCountsStillLoad()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        var cut = await OpenWithPickedMatchAsync();
        var counts = HoldCounts();

        // Act
        var save = ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
        counts.SetResult(_host.Responses.Ok(BowlerAddressCountsResponseFactory.Create()));
        await save;
    }

    [Fact(DisplayName = "Older counts that arrive late should not replace newer ones")]
    public async Task Save_ShouldKeepNewestCounts_WhenOlderAnswerArrivesLast()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        _host.SetupSave(_second.BowlerId, _host.Responses.Accepted());
        var cut = await OpenWithPickedMatchAsync();
        var older = HoldCounts();
        var firstSave = ClickAsync(cut, "Save");
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
        await LookUpAsync(cut);
        await PickMatchAsync(cut);
        var newer = HoldCounts();
        var secondSave = ClickAsync(cut, "Save");

        // Act
        await cut.InvokeAsync(() => newer.SetResult(_host.Responses.Ok(BowlerAddressCountsResponseFactory.Create(unverified: 5))));
        await cut.InvokeAsync(() => older.SetResult(_host.Responses.Ok(BowlerAddressCountsResponseFactory.Create(unverified: 9))));
        await firstSave;
        await secondSave;

        // Assert
        cut.Markup.ShouldContain("5 bowler addresses are not verified");
        cut.Markup.ShouldNotContain("9 bowler addresses are not verified");
    }

    [Fact(DisplayName = "Paging while the next bowler loads should reload the saved bowler")]
    public async Task Save_ShouldReloadSavedBowler_WhenPagedDuringAdvance()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        _host.SetupLists((_, _, _) => Task.FromResult(Page([_first, _second], totalItems: 40)));
        var cut = await OpenWithPickedMatchAsync();
        var advance = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        _host.SetupLists((_, _, page) => page == 1 ? advance.Task : Task.FromResult(Page([_third], totalItems: 40, pageNumber: 2)));
        var save = ClickAsync(cut, "Save");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(page: 2, bowlerId: _first.BowlerId)));

        // Act
        advance.SetResult(Page([_first, _second], totalItems: 40));
        await save;

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Api.Verify(
            x => x.GetBowlerAddressAsync(_first.BowlerId, It.IsAny<CancellationToken>()), Times.Exactly(2)));
        _host.Navigation.Uri.ShouldContain("page=2");
        cut.Markup.ShouldNotContain("Saving...");
    }

    [Fact(DisplayName = "The fields should be locked while a save is running")]
    public async Task Save_ShouldLockFields_WhileRunning()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
        _host.SetupSave(_first.BowlerId, () => pending.Task);
        var cut = await OpenWithPickedMatchAsync();

        // Act
        var save = ClickAsync(cut, "Save");

        // Assert
        cut.FindAll("fieldset.panel-lock").ShouldAllBe(fieldset => fieldset.HasAttribute("disabled"));
        cut.FindAll("fieldset.panel-lock").ShouldNotBeEmpty();
        pending.SetResult(_host.Responses.Accepted());
        await save;
    }

    [Fact(DisplayName = "The fields should be locked while a resend is running")]
    public async Task Resend_ShouldLockFields_WhileRunning()
    {
        // Arrange
        _host.SetupBowler(Unverified(_first) with { SoftwareSendStatus = "Failed", IsNotSent = true, CanRetrySend = true });
        var pending = new TaskCompletionSource<IApiResponse>();
        _host.Api.Setup(x => x.ResendBowlerAddressAsync(_first.BowlerId, It.IsAny<CancellationToken>())).Returns(pending.Task);
        var cut = Open();

        // Act
        var resend = ClickAsync(cut, "Try again");

        // Assert
        cut.Find("fieldset.panel-lock").HasAttribute("disabled").ShouldBeTrue();
        pending.SetResult(_host.Responses.Accepted(HttpStatusCode.Accepted));
        await resend;
        await cut.WaitForAssertionAsync(() => cut.Find("fieldset.panel-lock").HasAttribute("disabled").ShouldBeFalse());
    }

    [Fact(DisplayName = "Leaving the page while Skip loads the next page should not pull the person back")]
    public async Task Skip_ShouldNotNavigate_WhenPersonLeftDuringFetch()
    {
        // Arrange
        var next = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        _host.SetupLists((_, _, page) => page == 2 ? next.Task : Task.FromResult(Page([_first], totalItems: 26)));
        var cut = Open();
        await LookUpAsync(cut);
        var skip = ClickAsync(cut, "Skip");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(Elsewhere));

        // Act
        next.SetResult(Page([_second], totalItems: 26, pageNumber: 2));
        await skip;

        // Assert
        _host.Navigation.Uri.ShouldEndWith(Elsewhere);
    }

    [Fact(DisplayName = "A second Skip should cancel the first one's fetch and ignore its answer")]
    public async Task Skip_ShouldCancelEarlierFetch_WhenClickedAgain()
    {
        // Arrange
        var earlier = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        var later = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        var pages = new Queue<TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>>([earlier, later]);
        _host.SetupLists((_, _, page) => page == 2 ? pages.Dequeue().Task : Task.FromResult(Page([_first], totalItems: 26)));
        var cut = Open();
        await LookUpAsync(cut);
        var firstSkip = ClickAsync(cut, "Skip");
        var secondSkip = ClickAsync(cut, "Skip");

        // Act
        await cut.InvokeAsync(() => earlier.SetResult(
            _host.Responses.Failed<PaginationResponse<BowlerAddressListItemResponse>>(HttpStatusCode.BadRequest)));
        await firstSkip;

        // Assert
        var fetches = _host.ListCalls.Where(call => call.Page == 2).ToList();
        fetches[0].Token.IsCancellationRequested.ShouldBeTrue();
        fetches[1].Token.IsCancellationRequested.ShouldBeFalse();
        _host.Toasts.Current.ShouldBeNull();
        await cut.InvokeAsync(() => later.SetResult(Page([_second], totalItems: 26, pageNumber: 2)));
        await secondSkip;
    }

    [Fact(DisplayName = "Opening another bowler should cancel a Skip's fetch")]
    public async Task Skip_ShouldCancelFetch_WhenAnotherBowlerOpened()
    {
        // Arrange
        var next = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        _host.SetupLists((_, _, page) => page == 2 ? next.Task : Task.FromResult(Page([_first], totalItems: 26)));
        var cut = Open();
        await LookUpAsync(cut);
        var skip = ClickAsync(cut, "Skip");

        // Act
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _third.BowlerId)));

        // Assert
        _host.ListCalls.Single(call => call.Page == 2).Token.IsCancellationRequested.ShouldBeTrue();
        await cut.InvokeAsync(() => next.SetResult(Page([_second], totalItems: 26, pageNumber: 2)));
        await skip;
        _host.Navigation.Uri.ShouldContain(_third.BowlerId);
    }

    [Fact(DisplayName = "A late list answer past the last page should not pull a person who left back")]
    public async Task Load_ShouldNotNavigate_WhenPersonLeftBeforePastEndAnswer()
    {
        // Arrange
        var past = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        _host.SetupLists((_, _, _) => past.Task);
        var cut = _host.Render("?page=9&bowler=" + _first.BowlerId);
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(Elsewhere));

        // Act
        await cut.InvokeAsync(() => past.SetResult(Page([], totalItems: 30, pageNumber: 9)));

        // Assert
        _host.Navigation.Uri.ShouldEndWith(Elsewhere);
    }

    [Fact(DisplayName = "A saved bowler that leaves the list should give way to the one now in its place")]
    public async Task Save_ShouldOpenRowAtOldPlace_WhenSavedBowlerLeftTheList()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        var cut = await OpenWithPickedMatchAsync();
        _host.SetupRows(_second, _third);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
    }

    [Fact(DisplayName = "Saving a bowler that is not on the shown page should reload the list and the bowler")]
    public async Task Save_ShouldReloadBoth_WhenBowlerNotOnPage()
    {
        // Arrange
        _host.SetupRows(_second);
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        var cut = await OpenWithPickedMatchAsync();
        var lists = _host.ListCalls.Count;

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Api.Verify(
            x => x.GetBowlerAddressAsync(_first.BowlerId, It.IsAny<CancellationToken>()), Times.Exactly(2)));
        _host.ListCalls.Count.ShouldBe(lists + 1);
        cut.Find("h2").TextContent.ShouldBe("Adams, Amy");
    }

    [Fact(DisplayName = "A save that empties a later page should fall back to the last page that is left")]
    public async Task Save_ShouldGoToLastPage_WhenPageEmptied()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        _host.SetupLists((_, _, _) => Task.FromResult(Page([_first], totalItems: 26, pageNumber: 2)));
        var cut = _host.Render("?page=2&bowler=" + _first.BowlerId);
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Adams, Amy"));
        await LookUpAsync(cut);
        await PickMatchAsync(cut);
        _host.SetupLists((_, _, page) => Task.FromResult(page == 2
            ? Page([], totalItems: 25, pageNumber: 2)
            : Page([_second], totalItems: 25)));

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Toasts.Current!.Title.ShouldBe("End of the list"));
        _host.Navigation.Uri.ShouldNotContain("page=2");
    }

    [Fact(DisplayName = "A list that cannot reload after a save should keep the saved bowler open")]
    public async Task Save_ShouldKeepBowlerOpen_WhenListReloadFails()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        var cut = await OpenWithPickedMatchAsync();
        _host.SetupLists((_, _, _) => Task.FromResult(
            _host.Responses.Failed<PaginationResponse<BowlerAddressListItemResponse>>(HttpStatusCode.BadRequest)));

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Api.Verify(
            x => x.GetBowlerAddressAsync(_first.BowlerId, It.IsAny<CancellationToken>()), Times.Exactly(2)));
        cut.Find(".addresses-list [role=alert]").ShouldNotBeNull();
        cut.Find("h2").TextContent.ShouldBe("Adams, Amy");
    }

    [Fact(DisplayName = "A save of the last row of a page should open the first of the next page")]
    public async Task Save_ShouldOpenNextPage_WhenSavedRowWasLast()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        _host.SetupLists((_, _, page) => Task.FromResult(page == 2
            ? Page([_second], totalItems: 26, pageNumber: 2)
            : Page([_first], totalItems: 26)));
        var cut = await OpenWithPickedMatchAsync();

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
        _host.Navigation.Uri.ShouldContain("page=2");
    }

    [Fact(DisplayName = "A next page that cannot load should keep the bowler and say so")]
    public async Task Skip_ShouldSayCouldNotSkip_WhenNextPageFails()
    {
        // Arrange
        _host.SetupLists((_, _, page) => Task.FromResult(page == 2
            ? _host.Responses.Failed<PaginationResponse<BowlerAddressListItemResponse>>(HttpStatusCode.BadRequest)
            : Page([_first], totalItems: 26)));
        var cut = Open();
        await LookUpAsync(cut);

        // Act
        await ClickAsync(cut, "Skip");

        // Assert
        _host.Toasts.Current!.Title.ShouldBe("Could not skip");
        cut.Find("h2").TextContent.ShouldBe("Adams, Amy");
    }

    [Fact(DisplayName = "Opening another bowler while the next one loads should still drop the saved row from the list")]
    public async Task Save_ShouldRefreshList_WhenAnotherBowlerOpenedDuringAdvance()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        _host.SetupRows(_first, _second, _third);
        var cut = await OpenWithPickedMatchAsync();
        var advance = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        var fetches = 0;
        _host.SetupLists((_, _, _) => ++fetches == 1 ? advance.Task : Task.FromResult(Page([_second, _third])));
        var save = ClickAsync(cut, "Save");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _third.BowlerId)));

        // Act
        await cut.InvokeAsync(() => advance.SetResult(Page([_second, _third])));
        await save;

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("a.list-row").Count.ShouldBe(2));
        cut.Find(".list-rows").GetAttribute("aria-busy").ShouldBe("false");
        cut.Find("h2").TextContent.ShouldBe("Cole, Cy");
    }

    [Theory(DisplayName = "A resend that answers after another bowler was opened should still say how it went")]
    [InlineData(HttpStatusCode.Accepted, "Send queued", TestDisplayName = "Queued")]
    [InlineData(HttpStatusCode.InternalServerError, "Send not queued", TestDisplayName = "Failed")]
    public async Task Resend_ShouldReportAndRefresh_WhenAnotherBowlerOpened(HttpStatusCode status, string title)
    {
        // Arrange
        _host.SetupBowler(Unverified(_first) with { SoftwareSendStatus = "Failed", IsNotSent = true, CanRetrySend = true });
        var pending = new TaskCompletionSource<IApiResponse>();
        _host.Api.Setup(x => x.ResendBowlerAddressAsync(_first.BowlerId, It.IsAny<CancellationToken>())).Returns(pending.Task);
        var cut = Open();
        var resend = ClickAsync(cut, "Try again");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _second.BowlerId)));
        var lists = _host.ListCalls.Count;

        // Act
        await cut.InvokeAsync(() => pending.SetResult(status == HttpStatusCode.Accepted
            ? _host.Responses.Accepted(status)
            : _host.Responses.FailedWrite(status)));
        await resend;

        // Assert
        _host.Toasts.Current!.Title.ShouldBe(title);
        _host.Toasts.Current.Message.ShouldContain("Adams, Amy");
        _host.ListCalls.Count.ShouldBe(lists + 1);
        cut.Find("h2").TextContent.ShouldBe("Baker, Bo");
    }

    [Fact(DisplayName = "A search that fires after the person left the page should not pull them back")]
    public async Task Search_ShouldNotNavigate_WhenPersonLeft()
    {
        // Arrange
        _host.SetupLists((_, _, page) => Task.FromResult(Page([_first], totalItems: 40, pageNumber: page)));
        var cut = _host.Render("?page=2&bowler=" + _first.BowlerId);
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Adams, Amy"));
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(Elsewhere));

        // Act
        await cut.Find("input[type=search]").InputAsync(new ChangeEventArgs { Value = "Zed" });

        // Assert
        _host.Navigation.Uri.ShouldEndWith(Elsewhere);
    }

    [Fact(DisplayName = "The search box should stop at the longest search the API takes")]
    public void Search_ShouldLimitLength()
    {
        // Arrange
        _host.SetupRows(_first);

        // Act
        var cut = Open();

        // Assert
        cut.Find("input[type=search]").GetAttribute("maxlength").ShouldBe("100");
    }

    [Fact(DisplayName = "A refused typed save should show why and keep the choices")]
    public async Task Save_ShouldKeepMatches_WhenTypedAddressRefused()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId,
            await _host.Responses.ProblemWriteAsync(HttpStatusCode.UnprocessableEntity, "The address is not complete."));
        var cut = Open();
        await LookUpAsync(cut);
        await KeepTypedAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        cut.Find(".mgmt-note-bad[role=alert]").TextContent.ShouldContain("The address is not complete.");
        cut.FindAll(".mgmt-matches").ShouldNotBeEmpty();
    }

    private IApiResponse<PaginationResponse<BowlerAddressListItemResponse>> Page(
        BowlerAddressListItemResponse[] rows, int? totalItems = null, int pageNumber = 1)
        => _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>(
            rows, totalItems: totalItems ?? rows.Length, pageNumber: pageNumber));

    private TaskCompletionSource<IApiResponse<BowlerAddressCountsResponse>> HoldCounts()
    {
        var counts = new TaskCompletionSource<IApiResponse<BowlerAddressCountsResponse>>();
        _host.Api.Setup(x => x.GetBowlerAddressCountsAsync(It.IsAny<CancellationToken>())).Returns(counts.Task);
        return counts;
    }

    private IRenderedComponent<BowlerAddresses> Open()
    {
        var cut = _host.Render(Query(_first.BowlerId));
        cut.WaitForAssertion(() => cut.Find("h2").TextContent.ShouldBe(_first.BowlerName));
        return cut;
    }

    private async Task<IRenderedComponent<BowlerAddresses>> OpenWithPickedMatchAsync()
    {
        var cut = Open();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);
        return cut;
    }
}