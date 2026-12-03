using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.Bowlers.Addresses;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.Bowlers.Addresses.BowlerAddressesPageData;

namespace Neba.Website.Tests.Management.Bowlers.Addresses;

[UnitTest]
[Component("Website.Management.BowlerAddresses")]
public sealed class BowlerAddressPanelTests : IDisposable
{
    private readonly BowlerAddressesHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "A bowler that is gone should say so and reload the list")]
    public void Open_ShouldSayGone_WhenNotFound()
    {
        // Arrange
        _host.SignInAsVerifier();
        var row = Row();
        _host.SetupRows(row);
        _host.SetupBowler(row.BowlerId, _host.Responses.Failed<BowlerAddressResponse>(HttpStatusCode.NotFound));

        // Act
        var cut = _host.Render(Query(row.BowlerId));

        // Assert
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("This bowler is no longer here."));
        _host.ListCalls.Count.ShouldBeGreaterThan(1);
    }

    [Fact(DisplayName = "A bowler that fails to load should offer to try again")]
    public async Task Open_ShouldOfferRetry_WhenLoadFails()
    {
        // Arrange
        _host.SignInAsVerifier();
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupBowler(row.BowlerId,
            _host.Responses.Failed<BowlerAddressResponse>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(Unverified(row)));
        var cut = _host.Render(Query(row.BowlerId));
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("This bowler could not be loaded."));

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.ShouldBe("Adams, Amy"));
    }

    [Theory(DisplayName = "The pill should say how far the address is verified")]
    [InlineData(true, true, false, "Verified", TestDisplayName = "Verified")]
    [InlineData(false, false, false, "No address", TestDisplayName = "No address")]
    [InlineData(false, true, true, "Can't be verified", TestDisplayName = "Can't be verified")]
    [InlineData(false, true, false, "Not verified", TestDisplayName = "Not verified")]
    public void Panel_ShouldShowStatus_WhenLoaded(bool verified, bool hasStreet, bool cannot, string expected)
    {
        // Arrange
        var row = Row();
        var bowler = Unverified(row) with { CannotBeVerified = cannot };

        if (verified)
        {
            bowler = bowler with { Latitude = 42, Longitude = -71 };
        }

        if (!hasStreet)
        {
            bowler = bowler with { Street = null };
        }

        // Act
        var cut = Open(row, bowler);

        // Assert
        cut.Find(".panel-head .mgmt-pill").TextContent.ShouldBe(expected);
    }

    [Fact(DisplayName = "A bowler with no address should get blank fields in the United States")]
    public void Panel_ShouldStartBlank_WhenThereIsNoAddress()
    {
        // Arrange
        var row = Row();
        var bowler = Unverified(row) with { Street = null, City = null, Region = null, Country = null, PostalCode = null };

        // Act
        var cut = Open(row, bowler);

        // Assert
        cut.Find(".panel-now").TextContent.ShouldContain("None on file");
        cut.Find("#bowler-street").GetAttribute("value").ShouldBeNullOrEmpty();
        cut.Find("#bowler-country").GetAttribute("value").ShouldBe("US");
        cut.Find("button[type=submit]").ClassList.ShouldContain("neba-btn-primary");
    }

    [Fact(DisplayName = "A person who may only view should see the facts and no action")]
    public void Panel_ShouldShowFactsOnly_WhenPersonMayNotVerify()
    {
        // Arrange
        var row = Row();
        var bowler = Unverified(row) with { SoftwareSendStatus = "Failed", IsNotSent = true, CanRetrySend = true };
        _host.SignInAsViewer();

        // Act
        var cut = Open(row, bowler, signIn: false);

        // Assert
        cut.Find(".mgmt-facts").TextContent.ShouldContain(bowler.Street!);
        cut.FindAll("form").ShouldBeEmpty();
        cut.Find(".addresses-work").QuerySelectorAll("button").ShouldBeEmpty();
        cut.Find(".mgmt-note[role=status]").TextContent.ShouldContain("Sending failed.");
    }

    [Theory(DisplayName = "The send note should say where the address stands with the software")]
    [InlineData("Failed", true, "US", true, "Sending failed. It was last tried on", TestDisplayName = "Failed")]
    [InlineData("Pending", true, "US", true, "The send did not run.", TestDisplayName = "Pending past cutoff")]
    [InlineData("Pending", false, "US", true, "Waiting to be sent to the software.", TestDisplayName = "Pending, recent")]
    [InlineData("TooLong", true, "US", true, "Street and unit, or city, is too long for the software. Shorten them", TestDisplayName = "Too long")]
    [InlineData("ChangedInSoftware", true, "US", true, "The address there changed first. If the next sync", TestDisplayName = "Changed")]
    [InlineData(null, false, "CA", true, "Addresses outside the US are not sent to the software.", TestDisplayName = "Outside the US")]
    [InlineData(null, false, "US", false, "This bowler is not in the software, so the address is not sent.", TestDisplayName = "Not in the software")]
    public void Panel_ShouldShowSendNote_WhenStateNeedsOne(string? status, bool isNotSent, string country, bool inSoftware, string expected)
    {
        // Arrange
        var row = Row();
        var bowler = Unverified(row) with
        {
            SoftwareSendStatus = status,
            SoftwareSendStatusAt = status is null ? null : new DateTimeOffset(2026, 11, 30, 18, 15, 0, TimeSpan.Zero),
            IsNotSent = isNotSent,
            Country = country,
            IsInSoftware = inSoftware,
        };

        // Act
        var cut = Open(row, bowler);

        // Assert
        var note = cut.Find(".addresses-work").QuerySelectorAll(".mgmt-note, .panel-line").Single();
        System.Text.RegularExpressions.Regex.Replace(note.TextContent, @"\s+", " ", default, TimeSpan.FromSeconds(1)).Trim().ShouldContain(expected);
    }

    [Fact(DisplayName = "A failed send should show its time in the person's own time zone")]
    public void Panel_ShouldShowLocalSendTime_WhenSendFailed()
    {
        // Arrange
        var row = Row();
        var sentAt = new DateTimeOffset(2026, 11, 30, 18, 15, 0, TimeSpan.Zero);
        var bowler = Unverified(row) with { SoftwareSendStatus = "Failed", SoftwareSendStatusAt = sentAt, IsNotSent = true };
        _host.TimeZone.Setup(x => x.ToLocalAsync(sentAt)).ReturnsAsync(sentAt.ToOffset(TimeSpan.FromHours(-5)));

        // Act
        var cut = Open(row, bowler);

        // Assert
        cut.Find(".mgmt-note").TextContent.ShouldContain("Nov 30, 2026 at 1:15 PM.");
    }

    [Theory(DisplayName = "Try again should be offered only when the send can be retried")]
    [InlineData(true, 1, TestDisplayName = "Can retry")]
    [InlineData(false, 0, TestDisplayName = "Cannot retry")]
    public void Panel_ShouldOfferResend_OnlyWhenItCanBeRetried(bool canRetry, int expected)
    {
        // Arrange
        var row = Row();
        var bowler = Unverified(row) with { SoftwareSendStatus = "Failed", IsNotSent = true, CanRetrySend = canRetry };

        // Act
        var cut = Open(row, bowler);

        // Assert
        cut.FindAll(".mgmt-note button").Count.ShouldBe(expected);
    }

    [Theory(DisplayName = "Try again should be blocked, with a reason, once the form holds something unsaved")]
    [InlineData(true, TestDisplayName = "After a field edit")]
    [InlineData(false, TestDisplayName = "After a pick")]
    public async Task Resend_ShouldBeBlocked_WhenFormHoldsSomething(bool editField)
    {
        // Arrange
        var row = Row();
        var bowler = Unverified(row) with { SoftwareSendStatus = "Failed", IsNotSent = true, CanRetrySend = true };
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        var cut = Open(row, bowler);

        if (editField)
        {
            await cut.Find("#bowler-street").ChangeAsync(new ChangeEventArgs { Value = "9 New St" });
        }
        else
        {
            await LookUpAsync(cut);
            await PickMatchAsync(cut);
        }

        // Act
        await cut.Find(".mgmt-note button").ClickAsync(new MouseEventArgs());

        // Assert
        cut.Find(".mgmt-note .blockable-reason").TextContent.ShouldBe("Save your changes before trying again.");
        _host.Api.Verify(x => x.ResendBowlerAddressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Look up should send the fields once, and say it is busy")]
    public async Task LookUp_ShouldSendFieldsOnce_WhenPressedTwice()
    {
        // Arrange
        var row = Row();
        var pending = new TaskCompletionSource<IApiResponse<LookUpAddressResponse>>();
#pragma warning disable VSTHRD003 // The test owns the completion source and completes it itself.
        var calls = _host.SetupLookUp(() => pending.Task);
#pragma warning restore VSTHRD003
        var bowler = Unverified(row);
        var cut = Open(row, bowler);
        var first = LookUpAsync(cut);

        // Act
        await LookUpAsync(cut);

        // Assert
        var button = cut.Find("button[type=submit]");
        button.TextContent.Trim().ShouldBe("Looking up...");
        button.GetAttribute("aria-busy").ShouldBe("true");
        calls.ShouldHaveSingleItem().Request.Street.ShouldBe(bowler.Street);
        _host.Api.Verify(x => x.SaveBowlerAddressAsync(It.IsAny<string>(), It.IsAny<Api.Contracts.Bowlers.SaveBowlerAddress.SaveBowlerAddressRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        pending.SetResult(_host.Responses.Ok(LookUpAddressResponseFactory.Create()));
        await first;
    }

    [Theory(DisplayName = "A lookup short of a field should say so under it and send nothing")]
    [InlineData("bowler-street", "Enter a street.", TestDisplayName = "Street")]
    [InlineData("bowler-region", "Choose a state or province.", TestDisplayName = "Region")]
    public async Task LookUp_ShouldShowFieldError_WhenFieldIsMissing(string id, string message)
    {
        // Arrange
        var row = Row();
        var cut = Open(row, Unverified(row));
        await cut.Find("#" + id).ChangeAsync(new ChangeEventArgs { Value = string.Empty });

        // Act
        await LookUpAsync(cut);

        // Assert
        cut.Find("#" + id + "-error").TextContent.ShouldBe(message);
        _host.LookupsApi.Verify(x => x.LookUpAddressAsync(It.IsAny<LookUpAddressRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "Saving a typed address short of a field should say so under it and save nothing")]
    [InlineData("bowler-city", "Enter a city.", TestDisplayName = "City")]
    [InlineData("bowler-postal-code", "Enter a ZIP or postal code.", TestDisplayName = "Postal code")]
    public async Task SaveTyped_ShouldShowFieldError_WhenFieldIsMissing(string id, string message)
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches: []));
        var cut = Open(row, Unverified(row));
        await cut.Find("#" + id).ChangeAsync(new ChangeEventArgs { Value = string.Empty });
        await LookUpAsync(cut);
        await KeepTypedAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        cut.Find("#" + id + "-error").TextContent.ShouldBe(message);
        _host.Api.Verify(x => x.SaveBowlerAddressAsync(It.IsAny<string>(), It.IsAny<Api.Contracts.Bowlers.SaveBowlerAddress.SaveBowlerAddressRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Matches should be offered with Keep what I typed and Skip, and Save blocked until a choice")]
    public async Task LookUp_ShouldOfferChoices_WhenMatchesCome()
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches:
        [
            AddressMatchResponseFactory.Create(matchToken: "one"),
            AddressMatchResponseFactory.Create(matchToken: "two", confidence: "Medium"),
        ]));
        var cut = Open(row, Unverified(row));

        // Act
        await LookUpAsync(cut);

        // Assert
        cut.FindAll(".mgmt-match input[type=radio]").Count.ShouldBe(3);
        cut.Find("[aria-live=polite]").TextContent.ShouldBe("2 possible matches");
        cut.Find(".blockable-reason").TextContent.ShouldBe("Choose a match, or keep what you typed.");
        Button(cut, "Skip").ShouldNotBeNull();
        cut.FindAll(".mgmt-choice-aside").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A partial match should not enable Save")]
    public async Task LookUp_ShouldKeepSaveBlocked_WhenOnlyPartialMatch()
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches: [AddressMatchResponseFactory.Create(isPartial: true)]));
        var cut = Open(row, Unverified(row));

        // Act
        await LookUpAsync(cut);

        // Assert
        cut.Find(".mgmt-match input[type=radio]").HasAttribute("disabled").ShouldBeTrue();
        Button(cut, "Save").GetAttribute("aria-disabled").ShouldBe("true");
        cut.Markup.ShouldContain("Only part of the address matched");
    }

    [Fact(DisplayName = "No matches should say so and still offer Keep what I typed")]
    public async Task LookUp_ShouldSayNoMatches_WhenNoneCome()
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches: []));
        var cut = Open(row, Unverified(row));

        // Act
        await LookUpAsync(cut);

        // Assert
        cut.Markup.ShouldContain("No matches. Check the spelling and look up again.");
        cut.FindAll("input[type=radio][value=typed]").Count.ShouldBe(1);
    }

    [Theory(DisplayName = "An unavailable lookup should alert, offer Keep what I typed without the checkbox, and allow another try")]
    [InlineData(true, TestDisplayName = "The map service is down")]
    [InlineData(false, TestDisplayName = "The call failed")]
    public async Task LookUp_ShouldOfferTypedOnly_WhenUnavailable(bool answered)
    {
        // Arrange
        var row = Row();
        var response = answered
            ? _host.Responses.Ok(LookUpAddressResponseFactory.Create(isAvailable: false))
            : _host.Responses.Failed<LookUpAddressResponse>(HttpStatusCode.InternalServerError);
        var calls = _host.SetupLookUp(() => Task.FromResult(response));
        var cut = Open(row, Unverified(row));
        await LookUpAsync(cut);

        // Act
        await KeepTypedAsync(cut);
        await LookUpAsync(cut);

        // Assert
        cut.Find(".panel-found [role=alert]").TextContent.ShouldContain("Lookup isn't available right now.");
        cut.Find(".mgmt-matches legend").TextContent.ShouldBe("Save without a match");
        cut.FindAll(".mgmt-choice-aside").ShouldBeEmpty();
        calls.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "A refused lookup should show the API's reason and no choices")]
    public async Task LookUp_ShouldShowReason_WhenRefused()
    {
        // Arrange
        var row = Row();
        var refused = await _host.Responses.ProblemAsync<LookUpAddressResponse>(HttpStatusCode.UnprocessableEntity, "That ZIP is not real.");
        _host.SetupLookUp(() => Task.FromResult(refused));
        var cut = Open(row, Unverified(row));

        // Act
        await LookUpAsync(cut);

        // Assert
        cut.Find(".panel-found [role=alert]").TextContent.Trim().ShouldBe("That ZIP is not real.");
        cut.FindAll(".mgmt-matches").ShouldBeEmpty();
    }

    [Theory(DisplayName = "The can't-be-verified box should start as the bowler is marked")]
    [InlineData(true, TestDisplayName = "Already marked")]
    [InlineData(false, TestDisplayName = "Not marked")]
    public async Task KeepTyped_ShouldTickBox_WhenBowlerIsMarked(bool marked)
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches: []));
        var cut = Open(row, Unverified(row) with { CannotBeVerified = marked });
        await LookUpAsync(cut);

        // Act
        await KeepTypedAsync(cut);

        // Assert
        cut.Find(".mgmt-choice-aside input").HasAttribute("checked").ShouldBe(marked);
    }

    [Fact(DisplayName = "A verified, unchanged address should hide the box and say keeping it changes nothing")]
    public async Task KeepTyped_ShouldHideBox_WhenAddressIsVerifiedAndUnchanged()
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches: []));
        var cut = Open(row, Unverified(row) with { Latitude = 42, Longitude = -71 });
        await LookUpAsync(cut);

        // Act
        await KeepTypedAsync(cut);

        // Assert
        cut.FindAll(".mgmt-choice-aside").ShouldBeEmpty();
        cut.Markup.ShouldContain("keeping it changes nothing");
    }

    [Theory(DisplayName = "Editing a field the lookup used should drop its results")]
    [InlineData("bowler-street", 0, TestDisplayName = "Street")]
    [InlineData("bowler-city", 0, TestDisplayName = "City")]
    [InlineData("bowler-region", 0, TestDisplayName = "Region")]
    [InlineData("bowler-postal-code", 0, TestDisplayName = "Postal code")]
    [InlineData("bowler-country", 0, TestDisplayName = "Country")]
    [InlineData("bowler-unit", 2, TestDisplayName = "Unit keeps them")]
    public async Task Edit_ShouldDropLookup_UnlessOnlyTheUnitChanged(string id, int radiosLeft)
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        var cut = Open(row, Unverified(row));
        await LookUpAsync(cut);
        await PickMatchAsync(cut);

        // Act
        await cut.Find("#" + id).ChangeAsync(new ChangeEventArgs { Value = id == "bowler-country" ? "CA" : "NH" });

        // Assert
        cut.FindAll(".mgmt-match input[type=radio]").Count.ShouldBe(radiosLeft);
    }

    [Fact(DisplayName = "Picking a match that drops a typed unit should warn under Unit, until another choice")]
    public async Task Pick_ShouldWarnAboutUnit_WhenMatchLeavesItOut()
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches: [AddressMatchResponseFactory.Create(street: "12 Main St")]));
        var cut = Open(row, Unverified(row) with { Street = "12 Main St Apt 2" });
        await LookUpAsync(cut);

        // Act
        await PickMatchAsync(cut);
        var warned = cut.Find("#bowler-unit-warning").TextContent;
        await KeepTypedAsync(cut);

        // Assert
        warned.ShouldStartWith("The street you typed names a unit");
        cut.Find("#bowler-unit-warning").TextContent.ShouldBeEmpty();
        cut.Find("#bowler-unit").GetAttribute("value").ShouldBeNullOrEmpty();
    }

    [Fact(DisplayName = "A region list that fails should be shown and can be loaded again")]
    public async Task Regions_ShouldOfferRetry_WhenTheyFail()
    {
        // Arrange
        var row = Row();
        var attempts = 0;
        _host.ReferenceData.Setup(x => x.GetCanadianProvincesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => ++attempts == 1
                ? ErrorOr.Error.Failure()
                : Neba.TestFactory.ReferenceData.CanadianProvinceResponseFactory.CreateAll().ToList());
        var cut = Open(row, Unverified(row));
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("The states and provinces could not be loaded."));

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldNotContain("The states and provinces could not be loaded."));
    }

    [Fact(DisplayName = "Skip should be offered only after a lookup")]
    public async Task Skip_ShouldAppear_OnlyAfterLookUp()
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create());
        var cut = Open(row, Unverified(row));
        var before = cut.FindAll("button").Count(button => button.TextContent.Trim() == "Skip");

        // Act
        await LookUpAsync(cut);

        // Assert
        before.ShouldBe(0);
        Button(cut, "Skip").ShouldNotBeNull();
    }

    [Fact(DisplayName = "A field error should clear once the field is edited")]
    public async Task LookUp_ShouldClearFieldError_WhenFieldIsEdited()
    {
        // Arrange
        var row = Row();
        var cut = Open(row, Unverified(row));
        await cut.Find("#bowler-street").ChangeAsync(new ChangeEventArgs { Value = string.Empty });
        await LookUpAsync(cut);

        // Act
        await cut.Find("#bowler-street").ChangeAsync(new ChangeEventArgs { Value = "9 New St" });

        // Assert
        cut.FindAll("#bowler-street-error").Where(error => error.TextContent.Length > 0).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Choosing Canada should offer its provinces")]
    public async Task Country_ShouldListProvinces_WhenCanadaChosen()
    {
        // Arrange
        var row = Row();
        var cut = Open(row, Unverified(row));

        // Act
        await cut.Find("#bowler-country").ChangeAsync(new ChangeEventArgs { Value = "CA" });

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("#bowler-region").InnerHtml.ShouldContain("value=\"ON\""));
    }

    [Fact(DisplayName = "With one partial and one full match only the full one can be picked")]
    public async Task LookUp_ShouldDisableOnlyPartialMatch_WhenMixed()
    {
        // Arrange
        var row = Row();
        _host.SetupLookUp(LookUpAddressResponseFactory.Create(matches:
        [
            AddressMatchResponseFactory.Create(matchToken: "part", isPartial: true),
            AddressMatchResponseFactory.Create(matchToken: "full"),
        ]));
        var cut = Open(row, Unverified(row));

        // Act
        await LookUpAsync(cut);

        // Assert
        cut.FindAll(".mgmt-match input[type=radio]:not([value=typed])")
            .Count(radio => radio.HasAttribute("disabled")).ShouldBe(1);
    }

    private IRenderedComponent<BowlerAddresses> Open(
        Api.Contracts.Bowlers.ListBowlerAddresses.BowlerAddressListItemResponse row, BowlerAddressResponse bowler, bool signIn = true)
    {
        if (signIn)
        {
            _host.SignInAsVerifier();
        }

        _host.SetupRows(row);
        _host.SetupBowler(bowler);
        var cut = _host.Render(Query(row.BowlerId));
        cut.WaitForAssertion(() => cut.Find("h2").ShouldNotBeNull());
        return cut;
    }
}