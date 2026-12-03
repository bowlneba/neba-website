using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.TestFactory;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.Bowlers.Addresses;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.Bowlers.Addresses.BowlerAddressesPageData;

namespace Neba.Website.Tests.Management.Bowlers.Addresses;

[UnitTest]
[Component("Website.Management.BowlerAddresses")]
public sealed class BowlerAddressesActionTests : IDisposable
{
    private readonly BowlerAddressesHost _host = new();
    private readonly BowlerAddressListItemResponse _first = Row("Adams, Amy");
    private readonly BowlerAddressListItemResponse _second = Row("Baker, Bo");

    public BowlerAddressesActionTests()
    {
        _host.SignInAsVerifier();
        _host.SetupAll(_first, _second);
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
    }

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "Saving a match should send its token, the version and the unit, then open the next bowler")]
    public async Task Save_ShouldSendTokenAndOpenNext_WhenMatchPicked()
    {
        // Arrange
        var saves = _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        var cut = Open();
        await cut.Find("#bowler-unit").ChangeAsync(new ChangeEventArgs { Value = "Apt 2" });
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        var input = saves.ShouldHaveSingleItem().Address;
        input.MatchToken.ShouldBe(AddressMatchResponseFactory.ValidMatchToken);
        input.Typed.ShouldBeNull();
        input.Unit.ShouldBe("Apt 2");
        input.Version.ShouldBe(Unverified(_first).Version);
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
        _host.Toasts.Current!.Title.ShouldBe("Address saved");
        _host.Toasts.Current.Message.ShouldNotContain(Unverified(_first).Street!);
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
        _host.Api.Verify(x => x.GetBowlerAddressCountsAsync(It.IsAny<CancellationToken>()), Times.AtLeast(2));
    }

    [Fact(DisplayName = "Keeping what was typed should send the fields and the mark, and no token")]
    public async Task Save_ShouldSendTypedFields_WhenTypedIsKept()
    {
        // Arrange
        var saves = _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        var cut = Open();
        await LookUpAsync(cut);
        await KeepTypedAsync(cut);
        await cut.Find(".mgmt-choice-aside input").ChangeAsync(new ChangeEventArgs { Value = true });

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        var input = saves.ShouldHaveSingleItem().Address;
        input.MatchToken.ShouldBeNull();
        input.Typed!.Street.ShouldBe(Unverified(_first).Street);
        input.CannotBeVerified.ShouldBeTrue();
    }

    [Fact(DisplayName = "The last bowler of a list should stay open after a save and say it was the last")]
    public async Task Save_ShouldSayEndOfList_WhenNothingFollows()
    {
        // Arrange
        _host.SetupSave(_second.BowlerId, _host.Responses.Accepted());
        var cut = Open(_second);
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Toasts.Current!.Title.ShouldBe("End of the list"));
        cut.Find("h2").TextContent.ShouldBe("Baker, Bo");
    }

    [Fact(DisplayName = "A save conflict should reload the bowler and say why")]
    public async Task Save_ShouldReloadWithReason_WhenConflict()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, await _host.Responses.ProblemWriteAsync(HttpStatusCode.Conflict, "Changed."));
        var cut = Open();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".mgmt-note-bad[role=alert]").TextContent.ShouldContain("Someone else changed this bowler first."));
        cut.FindAll(".mgmt-matches").ShouldBeEmpty();
        _host.Api.Verify(x => x.GetBowlerAddressAsync(_first.BowlerId, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "A refused match should show the reason and ask for a new lookup")]
    public async Task Save_ShouldDropMatches_WhenTokenRefused()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId,
            await _host.Responses.ProblemWriteAsync(HttpStatusCode.UnprocessableEntity, "The match has expired. Look up again."));
        var cut = Open();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        cut.Find(".mgmt-note-bad[role=alert]").TextContent.ShouldContain("The match has expired. Look up again.");
        cut.FindAll(".mgmt-matches").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A save that fails without an answer should say it may not have saved, once, with a reload")]
    public async Task Save_ShouldSayUnknown_WhenCallFails()
    {
        // Arrange
        var saves = _host.SetupSave(_first.BowlerId, _host.Responses.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = Open();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        cut.Find(".mgmt-note-bad[role=alert]").TextContent.ShouldContain("The save may or may not have gone through.");
        Button(cut, "Reload").ShouldNotBeNull();
        saves.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A bowler gone at save time should show as gone")]
    public async Task Save_ShouldSayGone_WhenNotFound()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, await _host.Responses.ProblemWriteAsync(HttpStatusCode.NotFound, "Gone."));
        var cut = Open();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("This bowler is no longer here."));
    }

    [Fact(DisplayName = "A save in progress should ignore a second click")]
    public async Task Save_ShouldSendOnce_WhenPressedTwice()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        var saves = _host.SetupSave(_first.BowlerId, () => pending.Task);
#pragma warning restore VSTHRD003
        var cut = Open();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);
        var first = ClickAsync(cut, "Save");

        // Act
        await ClickAsync(cut, "Saving...");

        // Assert
        saves.Count.ShouldBe(1);
        pending.SetResult(_host.Responses.Accepted());
        await first;
    }

    [Fact(DisplayName = "Leaving during a save should still say how it ended")]
    public async Task Save_ShouldToastOutcome_WhenPersonHasMovedOn()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.SetupSave(_first.BowlerId, () => pending.Task);
#pragma warning restore VSTHRD003
        var cut = Open();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);
        var save = ClickAsync(cut, "Save");
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _second.BowlerId)));
        await cut.Find("button.confirm-action-modal-confirm").ClickAsync(new MouseEventArgs());

        // Act
        pending.SetResult(_host.Responses.FailedWrite(HttpStatusCode.InternalServerError));
        await save;

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Toasts.Current!.Title.ShouldBe("Address not saved"));
        cut.Find("h2").TextContent.ShouldBe("Baker, Bo");
    }

    [Fact(DisplayName = "Skip should open the next bowler without asking when only a choice was made")]
    public async Task Skip_ShouldOpenNextWithoutPrompt_WhenOnlyChoiceMade()
    {
        // Arrange
        var cut = Open();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Skip");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Skip should ask first when field text was edited")]
    public async Task Skip_ShouldPrompt_WhenTextEdited()
    {
        // Arrange
        var cut = Open();
        await cut.Find("#bowler-street").ChangeAsync(new ChangeEventArgs { Value = "9 New St" });
        await LookUpAsync(cut);

        // Act
        await ClickAsync(cut, "Skip");

        // Assert
        cut.Find(".neba-modal-backdrop").TextContent.ShouldContain("Discard unsaved changes?");
        cut.Find("h2").TextContent.ShouldBe("Adams, Amy");
    }

    [Fact(DisplayName = "Skip from the last bowler should wrap to the first")]
    public async Task Skip_ShouldWrapToStart_WhenOnLastRow()
    {
        // Arrange
        var cut = Open(_second);
        await LookUpAsync(cut);

        // Act
        await ClickAsync(cut, "Skip");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Adams, Amy"));
    }

    [Fact(DisplayName = "Skip from the last row of a page should open the first of the next page")]
    public async Task Skip_ShouldGoToNextPage_WhenThereIsOne()
    {
        // Arrange
        var one = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([_first], totalItems: 26, pageNumber: 1));
        var two = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([_second], totalItems: 26, pageNumber: 2));
        _host.SetupLists((_, _, page) => Task.FromResult(page == 2 ? two : one));
        var cut = Open();
        await LookUpAsync(cut);

        // Act
        await ClickAsync(cut, "Skip");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
        _host.Navigation.Uri.ShouldContain("page=2");
    }

    [Fact(DisplayName = "Try again should resend once, stay on the bowler and reload it")]
    public async Task Resend_ShouldCallOnceAndReload_WhenItWorks()
    {
        // Arrange
        _host.SetupBowler(Unverified(_first) with { SoftwareSendStatus = "Failed", IsNotSent = true, CanRetrySend = true });
        _host.SetupResend(_first.BowlerId, _host.Responses.Accepted(HttpStatusCode.Accepted));
        var cut = Open();

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Toasts.Current!.Title.ShouldBe("Send queued"));
        cut.Find("h2").TextContent.ShouldBe("Adams, Amy");
        _host.Api.Verify(x => x.ResendBowlerAddressAsync(_first.BowlerId, It.IsAny<CancellationToken>()), Times.Once);
        _host.Api.Verify(x => x.GetBowlerAddressAsync(_first.BowlerId, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Theory(DisplayName = "A resend that does not go through should say why in the right words")]
    [InlineData(HttpStatusCode.Conflict, "This address cannot be sent again.", TestDisplayName = "Conflict")]
    [InlineData(HttpStatusCode.UnprocessableEntity, "This address cannot be sent again.", TestDisplayName = "Refused")]
    [InlineData(HttpStatusCode.InternalServerError, "The address may or may not have been queued.", TestDisplayName = "No answer")]
    public async Task Resend_ShouldShowReason_WhenItFails(HttpStatusCode status, string expected)
    {
        // Arrange
        _host.SetupBowler(Unverified(_first) with { SoftwareSendStatus = "Failed", IsNotSent = true, CanRetrySend = true });
        _host.SetupResend(_first.BowlerId, status == HttpStatusCode.InternalServerError
            ? _host.Responses.FailedWrite(status)
            : await _host.Responses.ProblemWriteAsync(status, "This address cannot be sent again."));
        var cut = Open();

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".mgmt-note-bad[role=alert]").TextContent.ShouldContain(expected));
    }

    [Theory(DisplayName = "A dirty form should ask before another bowler opens")]
    [InlineData("field", TestDisplayName = "Field edit")]
    [InlineData("match", TestDisplayName = "Match picked")]
    [InlineData("typed", TestDisplayName = "Keep what I typed")]
    public async Task Leave_ShouldPrompt_WhenFormIsDirty(string kind)
    {
        // Arrange
        var cut = Open();

        if (kind == "field")
        {
            await cut.Find("#bowler-street").ChangeAsync(new ChangeEventArgs { Value = "9 New St" });
        }
        else
        {
            await LookUpAsync(cut);
            await (kind == "match" ? PickMatchAsync(cut) : KeepTypedAsync(cut));
        }

        // Act
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _second.BowlerId)));

        // Assert
        cut.Find(".neba-modal-backdrop").TextContent.ShouldContain("Discard unsaved changes?");
        cut.Find("h2").TextContent.ShouldBe("Adams, Amy");
    }

    [Theory(DisplayName = "A clean form, or paging with the same bowler, should not ask")]
    [InlineData(false, TestDisplayName = "Only looked up, then another bowler")]
    [InlineData(true, TestDisplayName = "Dirty, then another page of the same bowler")]
    public async Task Leave_ShouldNotPrompt_WhenNothingIsLost(bool dirtyAndPaging)
    {
        // Arrange
        var page = _host.Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>([_first, _second], totalItems: 40));
        _host.SetupLists((_, _, _) => Task.FromResult(page));
        var cut = Open();

        if (dirtyAndPaging)
        {
            await cut.Find("#bowler-street").ChangeAsync(new ChangeEventArgs { Value = "9 New St" });
        }
        else
        {
            await LookUpAsync(cut);
        }

        // Act
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(
            dirtyAndPaging ? BowlerAddressesModule.Href(page: 2, bowlerId: _first.BowlerId) : BowlerAddressesModule.Href(bowlerId: _second.BowlerId)));

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe(dirtyAndPaging ? "Adams, Amy" : "Baker, Bo"));
    }

    [Fact(DisplayName = "Undoing a field edit should make the form clean again")]
    public async Task Leave_ShouldNotPrompt_WhenEditWasUndone()
    {
        // Arrange
        var cut = Open();
        await cut.Find("#bowler-street").ChangeAsync(new ChangeEventArgs { Value = "9 New St" });
        await cut.Find("#bowler-street").ChangeAsync(new ChangeEventArgs { Value = Unverified(_first).Street });

        // Act
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _second.BowlerId)));

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
    }

    [Fact(DisplayName = "The second bowler should start clean and be tracked too")]
    public async Task Leave_ShouldPromptAgain_WhenSecondBowlerIsEdited()
    {
        // Arrange
        var cut = Open();
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _second.BowlerId)));
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
        await cut.Find("#bowler-street").ChangeAsync(new ChangeEventArgs { Value = "9 New St" });

        // Act
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _first.BowlerId)));

        // Assert
        cut.Find(".neba-modal-backdrop").TextContent.ShouldContain("Discard unsaved changes?");
    }

    [Theory(DisplayName = "Focus should move to the heading after a person's pick, not on first load")]
    [InlineData(false, 0, TestDisplayName = "First load")]
    [InlineData(true, 1, TestDisplayName = "After picking a row")]
    public async Task Focus_ShouldMoveToHeading_OnlyAfterAPick(bool pick, int expected)
    {
        // Arrange
        var cut = Open();

        // Act
        if (pick)
        {
            await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _second.BowlerId)));
            await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
        }

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Ctx.JSInterop.Invocations
            .Count(invocation => invocation.Identifier == "Blazor._internal.domWrapper.focus").ShouldBe(expected));
    }

    [Theory(DisplayName = "Leaving a bowler, or the page, should cancel its lookup")]
    [InlineData(false, TestDisplayName = "Another bowler")]
    [InlineData(true, TestDisplayName = "The page is disposed")]
    public async Task Cancel_ShouldStopLookup_WhenLeft(bool dispose)
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse<LookUpAddressResponse>>();
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        var calls = _host.SetupLookUp(() => pending.Task);
#pragma warning restore VSTHRD003
        var cut = Open();
        var lookup = LookUpAsync(cut);

        // Act
        if (dispose)
        {
            await _host.Ctx.DisposeComponentsAsync();
        }
        else
        {
            await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlerAddressesModule.Href(bowlerId: _second.BowlerId)));
        }

        pending.SetResult(_host.Responses.Ok(LookUpAddressResponseFactory.Create()));
        await lookup;

        // Assert
        calls.ShouldHaveSingleItem().Token.IsCancellationRequested.ShouldBeTrue();

        if (!dispose)
        {
            await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Baker, Bo"));
            cut.FindAll(".mgmt-matches").ShouldBeEmpty();
        }
    }

    [Fact(DisplayName = "Keeping a marked address while the map is down should keep the mark")]
    public async Task Save_ShouldKeepMark_WhenLookupUnavailable()
    {
        // Arrange
        _host.SetupBowler(Unverified(_first) with { CannotBeVerified = true });
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(isAvailable: false));
        var saves = _host.SetupSave(_first.BowlerId, _host.Responses.Accepted());
        var cut = Open();
        await LookUpAsync(cut);
        await KeepTypedAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        saves.ShouldHaveSingleItem().Address.CannotBeVerified.ShouldBeTrue();
    }

    [Fact(DisplayName = "Skip with no other bowler should say so")]
    public async Task Skip_ShouldSayNothingToSkipTo_WhenListHasOneBowler()
    {
        // Arrange
        _host.SetupRows(_first);
        var cut = Open();
        await LookUpAsync(cut);

        // Act
        await ClickAsync(cut, "Skip");

        // Assert
        _host.Toasts.Current!.Title.ShouldBe("Nothing to skip to");
        cut.Find("h2").TextContent.ShouldBe("Adams, Amy");
    }

    [Fact(DisplayName = "A resend of a bowler that is gone should show as gone")]
    public async Task Resend_ShouldSayGone_WhenNotFound()
    {
        // Arrange
        _host.SetupBowler(Unverified(_first) with { SoftwareSendStatus = "Failed", IsNotSent = true, CanRetrySend = true });
        _host.SetupResend(_first.BowlerId, await _host.Responses.ProblemWriteAsync(HttpStatusCode.NotFound, "Gone."));
        var cut = Open();

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("This bowler is no longer here."));
    }

    [Fact(DisplayName = "A reload after a conflict should move focus to the heading")]
    public async Task Save_ShouldFocusHeading_WhenReloadedAfterConflict()
    {
        // Arrange
        _host.SetupSave(_first.BowlerId, await _host.Responses.ProblemWriteAsync(HttpStatusCode.Conflict, "Changed."));
        var cut = Open();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => _host.Ctx.JSInterop.Invocations
            .Count(invocation => invocation.Identifier == "Blazor._internal.domWrapper.focus").ShouldBe(1));
    }

    private IRenderedComponent<BowlerAddresses> Open(BowlerAddressListItemResponse? row = null)
    {
        var target = row ?? _first;
        var cut = _host.Render(Query(target.BowlerId));
        cut.WaitForAssertion(() => cut.Find("h2").TextContent.ShouldBe(target.BowlerName));
        return cut;
    }
}
