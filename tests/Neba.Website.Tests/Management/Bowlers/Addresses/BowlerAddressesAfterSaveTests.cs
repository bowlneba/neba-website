#pragma warning disable VSTHRD003 // The tests own their completion sources and complete them themselves.

using System.Net;

using Bunit;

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
    public async Task Save_ShouldNotNavigate_WhenPersonLeftDuringCounts()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        var cut = await OpenWithPickedMatchAsync();
        var counts = HoldCounts();
        var save = ClickAsync(cut, "Save");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(Elsewhere));

        // Act
        counts.SetResult(_host.Responses.Ok(BowlerAddressCountsResponseFactory.Create()));
        await save;

        // Assert
        _host.Navigation.Uri.ShouldEndWith(Elsewhere);
    }

    [Fact(DisplayName = "Changing the filter while a save finishes should still load the new list")]
    public async Task Save_ShouldLeaveNewListLoading_WhenFilterChangedDuringCounts()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        var cut = await OpenWithPickedMatchAsync();
        var counts = HoldCounts();
        var save = ClickAsync(cut, "Save");
        var verified = new TaskCompletionSource<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>();
        _host.SetupLists((_, _, _) => verified.Task);
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href("verified")));

        // Act
        counts.SetResult(_host.Responses.Ok(BowlerAddressCountsResponseFactory.Create()));
        await cut.InvokeAsync(() => verified.SetResult(Page([_third])));
        await save;

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Cole, Cy"));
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
