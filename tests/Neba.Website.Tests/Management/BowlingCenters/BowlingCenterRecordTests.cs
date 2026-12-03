using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.BowlingCenters;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;

namespace Neba.Website.Tests.Management.BowlingCenters;

[UnitTest]
[Component("Website.Management.BowlingCenters")]
public sealed class BowlingCenterRecordTests : IDisposable
{
    private readonly CenterRecordHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "The facts, address, coordinates and lanes should show, with a back link and help")]
    public async Task Record_ShouldShowFacts_WhenLoaded()
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create(emailAddress: "desk@example.com", latitude: 42.5, longitude: -71.25);

        // Act
        var cut = await OpenAsync(record);

        // Assert
        cut.Find(".record-back a").GetAttribute("href").ShouldBe(BowlingCentersModule.Route);
        cut.FindComponent<ManagementPageHeader>().Instance.HelpDocName.ShouldBe("verify-bowling-center-address");
        cut.Find(".record-facts").TextContent.ShouldContain(record.CertificationNumber);
        cut.Find(".record-facts a[href^=mailto]").TextContent.ShouldBe("desk@example.com");
        cut.Find(".record-address").TextContent.ShouldContain(record.Street);
        cut.Markup.ShouldContain("42.50000");
        cut.Markup.ShouldContain("-71.25000");
        cut.Find("table").ClassList.ShouldNotContain("neba-data-table");
        cut.FindAll("tbody tr").Count.ShouldBe(record.LaneRanges.Count);
    }

    [Theory(DisplayName = "A placeholder certification number should be blank")]
    [InlineData("x7003", TestDisplayName = "Lower case")]
    [InlineData("X7003", TestDisplayName = "Upper case")]
    public async Task Record_ShouldHidePlaceholderNumber_WhenItStartsWithX(string number)
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create() with { CertificationNumber = number };

        // Act
        var cut = await OpenAsync(record);

        // Assert
        cut.Find(".record-facts").TextContent.ShouldNotContain(number);
    }

    [Theory(DisplayName = "Only an http or https website should be a link")]
    [InlineData("https://example.com/a", 1, TestDisplayName = "https")]
    [InlineData("http://example.com", 1, TestDisplayName = "http")]
    [InlineData("javascript:alert(1)", 0, TestDisplayName = "Script")]
    [InlineData("example.com", 0, TestDisplayName = "No scheme")]
    public async Task Record_ShouldLinkWebsite_OnlyWhenItIsHttp(string website, int links)
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create(website: website);

        // Act
        var cut = await OpenAsync(record);

        // Assert
        cut.FindAll(".record-facts a[target=_blank]").Count.ShouldBe(links);
    }

    [Theory(DisplayName = "A record that does not load should say so")]
    [InlineData(HttpStatusCode.NotFound, "Bowling center not found.", TestDisplayName = "Not found")]
    [InlineData(HttpStatusCode.InternalServerError, "This bowling center could not be loaded.", TestDisplayName = "Failed")]
    public async Task Load_ShouldSayWhy_WhenItFails(HttpStatusCode status, string text)
    {
        // Arrange
        _host.SignInAsVerifier();
        _host.SetupRecord(CenterRecordHost.Number, _host.Responses.Failed<BowlingCenterRecordResponse>(status));

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain(text));
        cut.Find(".record-back a").GetAttribute("href").ShouldBe(BowlingCentersModule.Route);
    }

    [Fact(DisplayName = "A person who may only view should have no Check address")]
    public async Task Record_ShouldOfferNoCheck_WhenPersonMayNotVerify()
    {
        // Arrange
        _host.SignInAsViewer();
        _host.SetupRecord(BowlingCenterRecordResponseFactory.Create());

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".record-address").ShouldNotBeNull());
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == "Check address");
    }

    [Fact(DisplayName = "Check address should open a prefilled form with no country field, and look up in the US")]
    public async Task Check_ShouldOpenPrefilledForm_WhenPressed()
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create();
        var calls = _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        var cut = await OpenAsync(record);
        await ClickAsync(cut, "Check address");

        // Act
        await LookUpAsync(cut);

        // Assert
        cut.Find("#center-street").GetAttribute("value").ShouldBe(record.Street);
        cut.FindAll("#center-country").ShouldBeEmpty();
        calls.ShouldHaveSingleItem().Request.Country.ShouldBe("US");
        cut.FindAll("input[type=radio][value=typed]").ShouldBeEmpty();
        cut.FindAll(".mgmt-choice-aside").ShouldBeEmpty();
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == "Skip");
    }

    [Theory(DisplayName = "Save should stay blocked with a reason until a match can be picked")]
    [InlineData("none", "No matches. Check the spelling and look up again.", "Nothing here can be saved yet.", TestDisplayName = "No match")]
    [InlineData("partial", "A center needs a full match.", "Nothing here can be saved yet.", TestDisplayName = "Partial only")]
    [InlineData("full", "Possible matches", "Look up and choose a match to save.", TestDisplayName = "Not yet picked")]
    [InlineData("down", "Lookup isn't available right now.", "Nothing here can be saved yet.", TestDisplayName = "Unavailable")]
    public async Task LookUp_ShouldBlockSave_UntilAMatchIsPicked(string kind, string text, string reason)
    {
        // Arrange
        _host.SetupLookUp(kind switch
        {
            "none" => LookUpAddressResponseFactory.Create(matches: []),
            "partial" => LookUpAddressResponseFactory.Create(matches: [AddressMatchResponseFactory.Create(isPartial: true)]),
            "down" => LookUpAddressResponseFactory.Create(isAvailable: false),
            _ => LookUpAddressResponseFactory.Create(),
        });
        var cut = await OpenFormAsync();

        // Act
        await LookUpAsync(cut);
        await ClickAsync(cut, "Save");

        // Assert
        cut.Find("section").TextContent.ShouldContain(text);
        Button(cut, "Save").GetAttribute("aria-disabled").ShouldBe("true");
        cut.Find(".blockable-reason").TextContent.ShouldBe(reason);
        _host.Api.Verify(x => x.SaveBowlingCenterAddressAsync(
            It.IsAny<string>(), It.IsAny<Api.Contracts.BowlingCenters.SaveBowlingCenterAddress.SaveBowlingCenterAddressRequest>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "A refused lookup should show the API's reason")]
    public async Task LookUp_ShouldShowReason_WhenRefused()
    {
        // Arrange
        var refused = await _host.Responses.ProblemAsync<LookUpAddressResponse>(HttpStatusCode.UnprocessableEntity, "That ZIP is not real.");
        _host.SetupLookUp(() => Task.FromResult(refused));
        var cut = await OpenFormAsync();

        // Act
        await LookUpAsync(cut);

        // Assert
        cut.Find(".mgmt-note-warn[role=alert]").TextContent.Trim().ShouldBe("That ZIP is not real.");
    }

    [Theory(DisplayName = "Editing after a lookup should drop it, unless only the unit changed")]
    [InlineData("center-street", 0, TestDisplayName = "Street")]
    [InlineData("center-unit", 2, TestDisplayName = "Unit")]
    public async Task Edit_ShouldDropLookup_UnlessOnlyTheUnitChanged(string id, int radios)
    {
        // Arrange
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches:
        [
            AddressMatchResponseFactory.Create(matchToken: "one"),
            AddressMatchResponseFactory.Create(matchToken: "two"),
        ]));
        var cut = await OpenFormAsync();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await cut.Find("#" + id).ChangeAsync(new ChangeEventArgs { Value = "9 New St" });

        // Assert
        cut.FindAll(".mgmt-match input[type=radio]").Count.ShouldBe(radios);
    }

    [Fact(DisplayName = "Save should send the token, version and unit, then toast, reload and close the form")]
    public async Task Save_ShouldSendTokenAndClose_WhenItWorks()
    {
        // Arrange
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        var saves = _host.SetupSave(CenterRecordHost.Number, _host.Responses.Accepted());
        var cut = await OpenFormAsync();
        await cut.Find("#center-unit").ChangeAsync(new ChangeEventArgs { Value = "Suite 2" });
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        var input = saves.ShouldHaveSingleItem().Address;
        input.MatchToken.ShouldBe(AddressMatchResponseFactory.ValidMatchToken);
        input.Unit.ShouldBe("Suite 2");
        input.Version.ShouldBe(BowlingCenterRecordResponseFactory.ValidVersion);
        _host.Toasts.Current!.Title.ShouldBe("Address saved");
        await cut.WaitForAssertionAsync(() => cut.Find(".record-address").ShouldNotBeNull());
        cut.FindAll("form").ShouldBeEmpty();
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
        _host.Api.Verify(x => x.GetBowlingCenterRecordAsync(CenterRecordHost.Number, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "A save in progress should ignore a second click and disable Cancel")]
    public async Task Save_ShouldSendOnce_WhenPressedTwice()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        var saves = _host.SetupSave(CenterRecordHost.Number, () => pending.Task);
#pragma warning restore VSTHRD003
        var cut = await OpenFormAsync();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);
        var first = ClickAsync(cut, "Save");

        // Act
        await ClickAsync(cut, "Saving...");

        // Assert
        saves.Count.ShouldBe(1);
        Button(cut, "Cancel").HasAttribute("disabled").ShouldBeTrue();
        pending.SetResult(_host.Responses.Accepted());
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        await first;
#pragma warning restore VSTHRD003
    }

    [Theory(DisplayName = "A save that does not go through should say why")]
    [InlineData(HttpStatusCode.Conflict, "Someone else saved this center first.", 0, TestDisplayName = "Conflict")]
    [InlineData(HttpStatusCode.UnprocessableEntity, "The match has expired.", 0, TestDisplayName = "Refused")]
    [InlineData(HttpStatusCode.InternalServerError, "The save may or may not have gone through.", 2, TestDisplayName = "No answer")]
    public async Task Save_ShouldSayWhy_WhenItFails(HttpStatusCode status, string text, int radios)
    {
        // Arrange
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches:
        [
            AddressMatchResponseFactory.Create(matchToken: "one"),
            AddressMatchResponseFactory.Create(matchToken: "two"),
        ]));
        _host.SetupSave(CenterRecordHost.Number, status == HttpStatusCode.InternalServerError
            ? _host.Responses.FailedWrite(status)
            : await _host.Responses.ProblemWriteAsync(status, "The match has expired."));
        var cut = await OpenFormAsync();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".mgmt-note-bad[role=alert]").TextContent.ShouldContain(text));
        cut.FindAll(".mgmt-match input[type=radio]").Count.ShouldBe(radios);
    }

    [Fact(DisplayName = "A center gone at save time should show as not found")]
    public async Task Save_ShouldSayNotFound_WhenGone()
    {
        // Arrange
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        _host.SetupSave(CenterRecordHost.Number, await _host.Responses.ProblemWriteAsync(HttpStatusCode.NotFound, "Gone."));
        var cut = await OpenFormAsync();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        cut.Markup.ShouldContain("Bowling center not found.");
    }

    [Theory(DisplayName = "Leaving should ask only when a field was edited or a match picked")]
    [InlineData("lookup", 0, TestDisplayName = "Lookup alone")]
    [InlineData("edit", 1, TestDisplayName = "Field edit")]
    [InlineData("pick", 1, TestDisplayName = "Match picked")]
    public async Task Leave_ShouldPrompt_OnlyWhenSomethingWouldBeLost(string kind, int prompts)
    {
        // Arrange
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        var cut = await OpenFormAsync();

        if (kind == "edit")
        {
            await cut.Find("#center-street").ChangeAsync(new ChangeEventArgs { Value = "9 New St" });
        }
        else
        {
            await LookUpAsync(cut);
        }

        if (kind == "pick")
        {
            await PickMatchAsync(cut);
        }

        // Act
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo(BowlingCentersModule.Route));

        // Assert
        cut.FindAll(".neba-modal-backdrop").Count.ShouldBe(prompts);
    }

    [Theory(DisplayName = "Cancel with changes should ask, and close only when confirmed")]
    [InlineData("button.confirm-action-modal-confirm", 0, TestDisplayName = "Discard")]
    [InlineData("button.confirm-action-modal-cancel", 1, TestDisplayName = "Keep editing")]
    public async Task Cancel_ShouldAskFirst_WhenFormHasChanges(string answer, int forms)
    {
        // Arrange
        var cut = await OpenFormAsync();
        await cut.Find("#center-street").ChangeAsync(new ChangeEventArgs { Value = "9 New St" });
        await ClickAsync(cut, "Cancel");
        cut.Find(".neba-modal-backdrop").TextContent.ShouldContain("Discard unsaved changes?");

        // Act
        await cut.Find(answer).ClickAsync(new());

        // Assert
        cut.FindAll("form").Count.ShouldBe(forms);
    }

    [Fact(DisplayName = "Cancel without changes should close at once, and reopening should start clean")]
    public async Task Cancel_ShouldCloseAtOnce_WhenFormIsClean()
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create();
        var cut = await OpenAsync(record);
        await ClickAsync(cut, "Check address");

        // Act
        await ClickAsync(cut, "Cancel");
        var closed = cut.FindAll("form").Count;
        await ClickAsync(cut, "Check address");

        // Assert
        closed.ShouldBe(0);
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
        cut.Find("#center-street").GetAttribute("value").ShouldBe(record.Street);
    }

    [Fact(DisplayName = "Disposing the page should cancel its lookup")]
    public async Task Dispose_ShouldCancelLookup_WhenRunning()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse<LookUpAddressResponse>>();
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        var calls = _host.SetupLookUp(() => pending.Task);
#pragma warning restore VSTHRD003
        var cut = await OpenFormAsync();
        var lookup = LookUpAsync(cut);

        // Act
        await _host.Ctx.DisposeComponentsAsync();
        pending.SetResult(_host.Responses.Ok(LookUpAddressResponseFactory.Create()));
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        await lookup;
#pragma warning restore VSTHRD003

        // Assert
        calls.ShouldHaveSingleItem().Token.IsCancellationRequested.ShouldBeTrue();
    }

    private async Task<IRenderedComponent<BowlingCenterRecord>> OpenAsync(BowlingCenterRecordResponse record)
    {
        _host.SignInAsVerifier();
        _host.SetupRecord(record);
        var cut = _host.Render(record.CertificationNumber);
        await cut.WaitForAssertionAsync(() => cut.Find(".record-address").ShouldNotBeNull());
        return cut;
    }

    private async Task<IRenderedComponent<BowlingCenterRecord>> OpenFormAsync()
    {
        var cut = await OpenAsync(BowlingCenterRecordResponseFactory.Create());
        await ClickAsync(cut, "Check address");
        return cut;
    }
}
