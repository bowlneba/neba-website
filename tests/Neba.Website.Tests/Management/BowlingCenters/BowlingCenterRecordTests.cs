using System.Net;

using Bunit;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Contact;
using Neba.TestFactory.ReferenceData;
using Neba.Website.Server.Components;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.BowlingCenters;
using Neba.Website.Server.Notifications;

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
        var record = BowlingCenterRecordResponseFactory.Create(latitude: 42.5, longitude: -71.25, emailAddress: "desk@example.com");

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

    [Fact(DisplayName = "The fields, Look up and the matches should be locked while a save is running")]
    public async Task Save_ShouldLockForm_WhileRunning()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.SetupSave(CenterRecordHost.Number, () => pending.Task);
#pragma warning restore VSTHRD003
        var cut = await OpenFormAsync();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        var save = ClickAsync(cut, "Save");

        // Assert
        var locks = cut.FindAll("fieldset.check-lock");
        locks.Count.ShouldBe(2);
        locks.ShouldAllBe(fieldset => fieldset.HasAttribute("disabled"));
        locks[0].QuerySelector("button[type=submit]").ShouldNotBeNull();
        locks[1].QuerySelector("input[type=radio]").ShouldNotBeNull();
        pending.SetResult(_host.Responses.Accepted());
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        await save;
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

    [Fact(DisplayName = "Try again after a failed load should show the record")]
    public async Task Load_ShouldShowRecord_WhenTriedAgain()
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create();
        _host.SignInAsVerifier();
        _host.SetupRecord(
            record.CertificationNumber,
            _host.Responses.Failed<BowlingCenterRecordResponse>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(record));
        var cut = _host.Render(record.CertificationNumber);
        await cut.WaitForAssertionAsync(() => cut.Find("[role=alert]").TextContent.ShouldContain("could not be loaded"));

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".record-address").TextContent.ShouldContain(record.Street));
    }

    [Fact(DisplayName = "Facts should label phone and fax, format the numbers, and say None for a missing email and website")]
    public async Task Record_ShouldLabelContacts_WhenLoaded()
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create(
            status: BowlingCenterStatus.Open,
            phoneNumbers:
            [
                PhoneNumberResponseFactory.Create(type: PhoneNumberType.Work, number: "15085551234"),
                PhoneNumberResponseFactory.Create(type: PhoneNumberType.Fax, number: "15085559876"),
            ]);

        // Act
        var cut = await OpenAsync(record);

        // Assert
        var facts = cut.FindAll(".record-facts dt")
            .Zip(cut.FindAll(".record-facts dd"), (term, value) => (Term: term.TextContent.Trim(), Value: value.TextContent.Trim()))
            .ToList();
        facts.ShouldContain(("Phone", "(508) 555-1234"));
        facts.ShouldContain(("Fax", "(508) 555-9876"));
        facts.ShouldContain(("Email", "None"));
        facts.ShouldContain(("Website", "None"));
        var pill = cut.Find(".record-facts .mgmt-pill");
        pill.TextContent.ShouldBe("Open");
        pill.ClassList.ShouldContain("mgmt-pill-good");
    }

    [Fact(DisplayName = "The page title should name the center")]
    public async Task Title_ShouldNameCenter_WhenLoaded()
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create(name: "Alpha Lanes");

        // Act
        var cut = await OpenAsync(record);

        // Assert
        Title(cut).ShouldBe("Alpha Lanes - BowlNEBA");
    }

    [Fact(DisplayName = "The page title of a missing center should fall back to Bowling Center")]
    public async Task Title_ShouldFallBack_WhenCenterIsMissing()
    {
        // Arrange
        _host.SignInAsVerifier();
        _host.SetupRecord(CenterRecordHost.Number, _host.Responses.Failed<BowlingCenterRecordResponse>(HttpStatusCode.NotFound));

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("Bowling center not found."));
        Title(cut).ShouldBe("Bowling Center - BowlNEBA");
    }

    [Theory(DisplayName = "A lookup short of a field should say so under it and send nothing")]
    [InlineData("center-street", "Enter a street.", TestDisplayName = "Street")]
    [InlineData("center-region", "Choose a state or province.", TestDisplayName = "State")]
    public async Task LookUp_ShouldShowFieldError_WhenFieldIsMissing(string id, string message)
    {
        // Arrange
        var cut = await OpenFormAsync();
        await cut.Find("#" + id).ChangeAsync(new ChangeEventArgs { Value = string.Empty });

        // Act
        await LookUpAsync(cut);

        // Assert
        cut.Find("#" + id + "-error").TextContent.ShouldBe(message);
        _host.LookupsApi.Verify(x => x.LookUpAddressAsync(It.IsAny<LookUpAddressRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Picking a match that drops a typed unit should warn")]
    public async Task Pick_ShouldWarnAboutUnit_WhenMatchDropsIt()
    {
        // Arrange
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        var cut = await OpenFormAsync();
        await cut.Find("#center-street").ChangeAsync(new ChangeEventArgs { Value = "5 Main St Suite 4" });
        await LookUpAsync(cut);

        // Act
        await PickMatchAsync(cut);

        // Assert
        cut.Find("#center-unit-warning").TextContent.ShouldContain("names a unit that this match leaves out");
    }

    [Fact(DisplayName = "States that fail to load should offer to try again")]
    public async Task Check_ShouldOfferRetry_WhenStatesFail()
    {
        // Arrange
        _host.ReferenceData.SetupSequence(x => x.GetUsStatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Failure())
            .ReturnsAsync(UsStateResponseFactory.CreateAll().ToList());
        var cut = await OpenFormAsync();
        await cut.WaitForAssertionAsync(() => cut.Find("[role=alert]").TextContent.ShouldContain("The states could not be loaded."));

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("#center-region option").Count.ShouldBeGreaterThan(2));
        cut.Markup.ShouldNotContain("The states could not be loaded.");
    }

    [Fact(DisplayName = "Reload after a save with no answer should load the record again and reopen a clean form")]
    public async Task Reload_ShouldReopenCleanForm_WhenSaveHadNoAnswer()
    {
        // Arrange
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        _host.SetupSave(CenterRecordHost.Number, _host.Responses.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = await OpenFormAsync();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);
        await ClickAsync(cut, "Save");

        // Act
        await ClickAsync(cut, "Reload");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("form").Count.ShouldBe(1));
        cut.FindAll(".mgmt-note-bad").ShouldBeEmpty();
        cut.FindAll(".mgmt-match").ShouldBeEmpty();
        _host.Api.Verify(x => x.GetBowlingCenterRecordAsync(CenterRecordHost.Number, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "The lanes and pairs should be totaled under the ranges")]
    public async Task Record_ShouldTotalLanes()
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create(laneRanges:
        [
            BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 1, endLane: 22),
            BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 27, endLane: 60)
        ]);

        // Act
        var cut = await OpenAsync(record);

        // Assert
        cut.Find(".record-lane-total").TextContent.ShouldBe("56 lanes, 28 pairs");
    }

    [Fact(DisplayName = "A center with no lanes should say so")]
    public async Task Record_ShouldSayNoLanes_WhenCenterHasNone()
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create(laneRanges: []);

        // Act
        var cut = await OpenAsync(record);

        // Assert
        cut.Markup.ShouldContain("No lanes recorded.");
        cut.FindAll(".record-lanes").ShouldBeEmpty();
        cut.FindAll(".record-lane-total").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Edit lanes should show only with the permission")]
    [InlineData(true, 1, TestDisplayName = "Editor")]
    [InlineData(false, 0, TestDisplayName = "Viewer")]
    public async Task Record_ShouldOfferLaneEdit_OnlyWithPermission(bool canEdit, int buttons)
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create();
        if (canEdit)
        {
            _host.SignInAsLaneEditor();
        }
        else
        {
            _host.SignInAsViewer();
        }

        _host.SetupRecord(record);

        // Act
        var cut = _host.Render(record.CertificationNumber);
        await cut.WaitForAssertionAsync(() => cut.Find(".record-address").ShouldNotBeNull());

        // Assert
        cut.FindAll(".record-edit-lanes").Count.ShouldBe(buttons);
    }

    [Fact(DisplayName = "Only one of the address check and the lane edit should open at a time")]
    public async Task Record_ShouldDisableTheOtherForm()
    {
        // Arrange
        _host.SignIn();
        var record = BowlingCenterRecordResponseFactory.Create();
        _host.SetupRecord(record);
        var cut = _host.Render(record.CertificationNumber);
        await cut.WaitForAssertionAsync(() => cut.Find(".record-address").ShouldNotBeNull());

        // Act
        await ClickAsync(cut, "Check address");
        var editDisabled = Button(cut, "Edit lanes").HasAttribute("disabled");
        await ClickAsync(cut, "Cancel");
        await ClickAsync(cut, "Edit lanes");

        // Assert
        editDisabled.ShouldBeTrue();
        Button(cut, "Check address").HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "A saved set of lanes should toast, show the new lanes and focus Edit lanes")]
    public async Task SaveLanes_ShouldShowNewLanes()
    {
        // Arrange
        var after = BowlingCenterRecordResponseFactory.Create(
            laneRanges: [BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 1, endLane: 20)]);
        var requests = _host.SetupSaveLanes(CenterRecordHost.Number, _host.Responses.Accepted());
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()), _host.Responses.Ok(after));
        await cut.Find("#lane-end-0").InputAsync(new ChangeEventArgs { Value = "20" });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".record-lane-total").TextContent.ShouldBe("20 lanes, 10 pairs"));
        requests.ShouldHaveSingleItem().Lanes.Ranges.ShouldHaveSingleItem().EndLane.ShouldBe(20);
        _host.Toasts.Current.ShouldNotBeNull().Message.ShouldBe($"{BowlingCenterFactory.ValidName} has 20 lanes, 10 pairs.");
        _host.Ctx.JSInterop.VerifyFocusAsyncInvoke(2);
    }

    [Fact(DisplayName = "A saved set with a failed reload should show the load error, and Try again should work")]
    public async Task SaveLanes_ShouldShowLoadError_WhenReloadFails()
    {
        // Arrange
        var record = BowlingCenterRecordResponseFactory.Create();
        _host.SetupSaveLanes(CenterRecordHost.Number, _host.Responses.Accepted());
        var cut = await OpenLanesAsync(
            _host.Responses.Ok(record),
            _host.Responses.Failed<BowlingCenterRecordResponse>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(record));
        await cut.Find("form").SubmitAsync();
        await cut.WaitForAssertionAsync(() => cut.Find("[role=alert]").TextContent.ShouldContain("could not be loaded"));

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".record-lane-total").ShouldNotBeNull());
        cut.FindAll("form").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A lane save refused as a conflict should reload, reopen and say so")]
    public async Task SaveLanes_ShouldReopen_OnConflict()
    {
        // Arrange
        var latest = BowlingCenterRecordResponseFactory.Create(
            laneRanges: [BowlingCenterRecordLaneRangeResponseFactory.Create(startLane: 1, endLane: 48)]);
        _host.SetupSaveLanes(CenterRecordHost.Number, await _host.Responses.ProblemWriteAsync(HttpStatusCode.Conflict, "Changed."));
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()), _host.Responses.Ok(latest));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".lane-notice").TextContent.ShouldContain("Someone else saved this center first. Here are the latest lanes."));
        cut.Find("#lane-end-0").GetAttribute("value").ShouldBe("48");
    }

    [Fact(DisplayName = "A lane save that breaks rules should list every message")]
    public async Task SaveLanes_ShouldListMessages_OnValidation()
    {
        // Arrange
        string[] reasons = ["Range 2-10 must start on an odd lane.", "Range 13-19 must end on an even lane."];
        _host.SetupSaveLanes(
            CenterRecordHost.Number, await _host.Responses.ProblemWriteAsync(HttpStatusCode.UnprocessableEntity, reasons));
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".lane-notice li").Select(li => li.TextContent).ShouldBe(reasons));
    }

    [Fact(DisplayName = "A lane save refused with no field errors should show the error's own message")]
    public async Task SaveLanes_ShouldShowDescription_WhenNoFieldErrors()
    {
        // Arrange
        _host.SetupSaveLanes(
            CenterRecordHost.Number, await _host.Responses.ProblemWriteAsync(HttpStatusCode.UnprocessableEntity, []));
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".lane-notice span").TextContent.ShouldNotBeNullOrWhiteSpace());
    }

    [Fact(DisplayName = "A conflict whose reload fails should show the load error, not the form")]
    public async Task SaveLanes_ShouldShowLoadError_WhenReloadAfterConflictFails()
    {
        // Arrange
        _host.SetupSaveLanes(CenterRecordHost.Number, await _host.Responses.ProblemWriteAsync(HttpStatusCode.Conflict, "Changed."));
        var cut = await OpenLanesAsync(
            _host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()),
            _host.Responses.Failed<BowlingCenterRecordResponse>(HttpStatusCode.InternalServerError));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("[role=alert]").TextContent.ShouldContain("could not be loaded"));
        cut.FindAll("form").ShouldBeEmpty();
        var toast = _host.Toasts.Current.ShouldNotBeNull();
        toast.Title.ShouldBe("Lanes not saved");
        toast.Message.ShouldBe($"Someone else saved {BowlingCenterFactory.ValidName} first.");
    }

    [Theory(DisplayName = "A plainly refused lane save should say so, not that it may have gone through")]
    [InlineData(HttpStatusCode.Forbidden, "You do not have permission to do this.", TestDisplayName = "No permission")]
    [InlineData(HttpStatusCode.TooManyRequests, "Too many tries.", TestDisplayName = "Rate limited")]
    public async Task SaveLanes_ShouldSayRefused(HttpStatusCode status, string text)
    {
        // Arrange
        _host.SetupSaveLanes(CenterRecordHost.Number, _host.Responses.FailedWrite(status));
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".lane-notice").TextContent.ShouldContain(text));
        cut.Find(".lane-notice").TextContent.ShouldNotContain("may or may not");
        cut.FindAll(".lane-notice button").ShouldBeEmpty();
    }

    [Theory(DisplayName = "A plainly refused address save should say so, not that it may have gone through")]
    [InlineData(HttpStatusCode.Forbidden, "You do not have permission to do this.", TestDisplayName = "No permission")]
    [InlineData(HttpStatusCode.TooManyRequests, "Too many tries.", TestDisplayName = "Rate limited")]
    public async Task Save_ShouldSayRefused(HttpStatusCode status, string text)
    {
        // Arrange
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        _host.SetupSave(CenterRecordHost.Number, _host.Responses.FailedWrite(status));
        var cut = await OpenFormAsync();
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".mgmt-note-bad[role=alert]").TextContent.ShouldContain(text));
        cut.Find(".mgmt-note-bad[role=alert]").TextContent.ShouldNotContain("may or may not");
    }

    [Fact(DisplayName = "A running reload should lock the lane form and load only once")]
    public async Task ReloadLanes_ShouldLockForm_WhileInFlight()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse<BowlingCenterRecordResponse>>();
        _host.SetupSaveLanes(CenterRecordHost.Number, _host.Responses.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));
        await cut.Find("form").SubmitAsync();
        await cut.WaitForAssertionAsync(() => cut.Find(".lane-notice").ShouldNotBeNull());
        var loads = 0;
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.Api.Setup(x => x.GetBowlingCenterRecordAsync(CenterRecordHost.Number, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                loads++;
                return pending.Task;
            });
#pragma warning restore VSTHRD003

        // Act
        var first = ClickAsync(cut, "Reload");
        var second = cut.Find(".lane-notice button").ClickAsync(new());
        var locked = cut.Find(".lane-lock").HasAttribute("disabled")
            && cut.Find(".lane-cancel").HasAttribute("disabled")
            && cut.Find("button[type=submit]").HasAttribute("disabled")
            && Button(cut, "Reloading...").HasAttribute("disabled");
        var formsAfterSecondClick = cut.FindAll("form").Count;
        pending.SetResult(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        await first;
        await second;
#pragma warning restore VSTHRD003

        // Assert
        locked.ShouldBeTrue();
        formsAfterSecondClick.ShouldBe(1);
        loads.ShouldBe(1);
        await cut.WaitForAssertionAsync(() => cut.FindAll("form").ShouldBeEmpty());
    }

    [Fact(DisplayName = "A lane save to a missing center should show not found")]
    public async Task SaveLanes_ShouldShowNotFound()
    {
        // Arrange
        _host.SetupSaveLanes(CenterRecordHost.Number, _host.Responses.FailedWrite(HttpStatusCode.NotFound));
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("Bowling center not found."));
    }

    [Fact(DisplayName = "A lane save with no answer should offer Reload, which closes the form and loads")]
    public async Task SaveLanes_ShouldOfferReload_WhenOutcomeUnknown()
    {
        // Arrange
        _host.SetupSaveLanes(CenterRecordHost.Number, _host.Responses.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));
        await cut.Find("form").SubmitAsync();
        await cut.WaitForAssertionAsync(() => cut.Find(".lane-notice").TextContent.ShouldContain("may or may not have gone through"));

        // Act
        await ClickAsync(cut, "Reload");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".record-lane-total").ShouldNotBeNull());
        cut.FindAll("form").ShouldBeEmpty();
        _host.Api.Verify(x => x.GetBowlingCenterRecordAsync(CenterRecordHost.Number, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "Reload should keep the form up while it loads, so focus has a button to return to")]
    public async Task ReloadLanes_ShouldNotShowSkeleton()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse<BowlingCenterRecordResponse>>();
        _host.SetupSaveLanes(CenterRecordHost.Number, _host.Responses.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));
        await cut.Find("form").SubmitAsync();
        await cut.WaitForAssertionAsync(() => cut.Find(".lane-notice").ShouldNotBeNull());
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.Api.Setup(x => x.GetBowlingCenterRecordAsync(CenterRecordHost.Number, It.IsAny<CancellationToken>()))
            .Returns(() => pending.Task);
#pragma warning restore VSTHRD003

        // Act
        var reload = ClickAsync(cut, "Reload");
        var formsWhileLoading = cut.FindAll("form").Count;
        pending.SetResult(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        await reload;
#pragma warning restore VSTHRD003

        // Assert
        formsWhileLoading.ShouldBe(1);
        await cut.WaitForAssertionAsync(() => cut.FindAll("form").ShouldBeEmpty());
        _host.Ctx.JSInterop.VerifyFocusAsyncInvoke(3);
    }

    [Theory(DisplayName = "Cancel of a lane edit should ask only when there are changes")]
    [InlineData(null, 0, 0, TestDisplayName = "Clean")]
    [InlineData("20", 1, 1, TestDisplayName = "Changed")]
    public async Task CancelLanes_ShouldAskOnlyWhenDirty(string? end, int prompts, int forms)
    {
        // Arrange
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));
        if (end is not null)
        {
            await cut.Find("#lane-end-0").InputAsync(new ChangeEventArgs { Value = end });
        }

        var guarded = cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;

        // Act
        await ClickAsync(cut, "Cancel");

        // Assert
        guarded.ShouldBe(end is not null);
        cut.FindAll(".neba-modal-backdrop").Count.ShouldBe(prompts);
        cut.FindAll("form").Count.ShouldBe(forms);
    }

    [Fact(DisplayName = "Discard should close a changed lane edit")]
    public async Task CancelLanes_ShouldClose_WhenDiscarded()
    {
        // Arrange
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));
        await cut.Find("#lane-end-0").InputAsync(new ChangeEventArgs { Value = "20" });
        await ClickAsync(cut, "Cancel");

        // Act
        await cut.Find("button.confirm-action-modal-confirm").ClickAsync(new());

        // Assert
        cut.FindAll("form").ShouldBeEmpty();
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();
        _host.Ctx.JSInterop.VerifyFocusAsyncInvoke(2);
    }

    [Fact(DisplayName = "A lane save in flight should lock the form and send only once")]
    public async Task SaveLanes_ShouldLockForm_WhileInFlight()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse>();
        var sent = 0;
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        _host.Api.Setup(x => x.SaveBowlingCenterLanesAsync(
                CenterRecordHost.Number, It.IsAny<SaveBowlingCenterLanesRequest>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                sent++;
                return pending.Task;
            });
#pragma warning restore VSTHRD003

        // Act
        var first = cut.Find("form").SubmitAsync();
        var second = cut.Find("form").SubmitAsync();
        var locked = cut.Find(".lane-lock").HasAttribute("disabled")
            && cut.Find(".lane-cancel").HasAttribute("disabled")
            && Button(cut, "Saving...").HasAttribute("disabled");
        pending.SetResult(_host.Responses.Accepted());
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        await first;
        await second;
#pragma warning restore VSTHRD003

        // Assert
        locked.ShouldBeTrue();
        sent.ShouldBe(1);
    }

    [Fact(DisplayName = "Moving to another center should close a changed lane edit")]
    public async Task Record_ShouldCloseLaneEdit_OnAnotherCenter()
    {
        // Arrange
        const string other = "54321";
        _host.SetupRecord(other, _host.Responses.Ok(BowlingCenterRecordResponseFactory.Create(certificationNumber: other)));
        var cut = await OpenLanesAsync(_host.Responses.Ok(BowlingCenterRecordResponseFactory.Create()));
        await cut.Find("#lane-end-0").InputAsync(new ChangeEventArgs { Value = "20" });

        // Act
        cut.Render(p => p.Add(x => x.CertificationNumber, other));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("form").ShouldBeEmpty());
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();
    }

    private async Task<IRenderedComponent<BowlingCenterRecord>> OpenLanesAsync(
        params IApiResponse<BowlingCenterRecordResponse>[] loads)
    {
        _host.SignInAsLaneEditor();
        _host.SetupRecord(CenterRecordHost.Number, loads);
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Find(".record-address").ShouldNotBeNull());
        await ClickAsync(cut, "Edit lanes");
        return cut;
    }

    private string Title(IRenderedComponent<BowlingCenterRecord> cut)
        => _host.Ctx.Render(cut.FindComponent<PageTitle>().Instance.ChildContent!).Markup.Trim();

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