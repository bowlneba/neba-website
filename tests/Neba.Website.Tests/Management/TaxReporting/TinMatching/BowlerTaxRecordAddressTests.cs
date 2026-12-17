using System.Net;

using Bunit;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.Website.Server.Components;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.TaxReporting.TinMatching.BowlerTaxRecordHost;

namespace Neba.Website.Tests.Management.TaxReporting.TinMatching;

[UnitTest]
[Component("Website.Management.TinMatching")]
public sealed class BowlerTaxRecordAddressTests : IDisposable
{
    private readonly BowlerTaxRecordHost _host = new(canVerifyAddresses: true);

    public void Dispose() => _host.Dispose();

    private static BowlerAddressResponse Verified() => BowlerAddressResponseFactory.Create() with { BowlerId = BowlerId };

    private static BowlerAddressResponse Unverified() => Verified() with { Latitude = null, Longitude = null };

    private void SetupAddresses(params BowlerAddressResponse[] addresses)
    {
        var queue = new Queue<BowlerAddressResponse>(addresses);
        _host.Bowlers.Setup(x => x.GetBowlerAddressAsync(BowlerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _host.Responses.Ok(queue.Count > 1 ? queue.Dequeue() : queue.Peek()));
    }

    [Fact(DisplayName = "A verified address should not be shown on the tax record")]
    public async Task Address_ShouldBeHidden_WhenVerified()
    {
        // Arrange
        _host.SetupProfiles(Profile(TinStatusValues.Verified));
        SetupAddresses(Verified());

        // Act
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => _host.Bowlers.Verify(
            x => x.GetBowlerAddressAsync(BowlerId, It.IsAny<CancellationToken>()), Times.Once));

        // Assert
        cut.FindAll("section[aria-label=Address]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Saving a picked match should send it and show the address as verified")]
    public async Task Save_ShouldSendMatchAndShowVerified_WhenAddressWasNotVerified()
    {
        // Arrange
        _host.SetupProfiles(Profile(TinStatusValues.Verified));
        SetupAddresses(Unverified(), Verified());
        var lookup = _host.Responses.Ok(LookUpAddressResponseFactory.Create());
        _host.Lookups.Setup(x => x.LookUpAddressAsync(It.IsAny<LookUpAddressRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lookup);
        List<SaveBowlerAddressRequest> sent = [];
        var saved = _host.Responses.Ok(new object());
        _host.Bowlers.Setup(x => x.SaveBowlerAddressAsync(BowlerId, It.IsAny<SaveBowlerAddressRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, SaveBowlerAddressRequest request, CancellationToken _) => sent.Add(request))
            .ReturnsAsync((IApiResponse)saved);

        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => Button(cut, "Look up"));

        // Act
        await LookUpAsync(cut);
        await cut.WaitForAssertionAsync(() => Button(cut, "Save"));
        await PickMatchAsync(cut);
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("section[aria-label=Address] .mgmt-pill").TextContent.ShouldBe("Verified"));
        sent.ShouldHaveSingleItem().Address.MatchToken.ShouldBe(AddressMatchResponseFactory.ValidMatchToken);
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();
    }

    [Fact(DisplayName = "Typing in the address should mark the page dirty")]
    public async Task Typing_ShouldMarkDirty_WhenAddressChanges()
    {
        // Arrange
        _host.SetupProfiles(Profile(TinStatusValues.Verified));
        SetupAddresses(Unverified());
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => Button(cut, "Look up"));

        // Act
        await cut.Find("section[aria-label=Address] input").ChangeAsync(new() { Value = "1 New Street" });

        // Assert
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
    }

    private static BowlerAddressResponse SendFailed()
        => Unverified() with { SoftwareSendStatus = "Failed", CanRetrySend = true, IsInSoftware = true };

    private void SetupLookUpAndSave(HttpStatusCode status)
    {
        var lookup = _host.Responses.Ok(LookUpAddressResponseFactory.Create());
        _host.Lookups.Setup(x => x.LookUpAddressAsync(It.IsAny<LookUpAddressRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lookup);
        _host.Bowlers.Setup(x => x.SaveBowlerAddressAsync(BowlerId, It.IsAny<SaveBowlerAddressRequest>(), It.IsAny<CancellationToken>()))
            .Returns(async () => await _host.Responses.ProblemWriteAsync(status, "The address was refused."));
    }

    [Theory(DisplayName = "A refused save should say what happened")]
    [InlineData(HttpStatusCode.Conflict, "Someone else changed this bowler first.", TestDisplayName = "Conflict")]
    [InlineData(HttpStatusCode.UnprocessableEntity, "The address was refused.", TestDisplayName = "Validation")]
    [InlineData(HttpStatusCode.InternalServerError, "The save may or may not have gone through.", TestDisplayName = "Unknown")]
    public async Task Save_ShouldExplainRefusal(HttpStatusCode status, string expected)
    {
        // Arrange
        _host.SetupProfiles(Profile(TinStatusValues.Verified));
        SetupAddresses(Unverified());
        SetupLookUpAndSave(status);
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => Button(cut, "Look up"));
        await LookUpAsync(cut);
        await cut.WaitForAssertionAsync(() => Button(cut, "Save"));
        await PickMatchAsync(cut);

        // Act
        await ClickAsync(cut, "Save");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("section[aria-label=Address]").TextContent.ShouldContain(expected));
    }

    [Theory(DisplayName = "An address that cannot be loaded should offer to try again, and a missing one show nothing")]
    [InlineData(HttpStatusCode.InternalServerError, 1, TestDisplayName = "Failed")]
    [InlineData(HttpStatusCode.NotFound, 0, TestDisplayName = "Not found")]
    public async Task Load_ShouldHandleFailure(HttpStatusCode status, int alerts)
    {
        // Arrange
        _host.SetupProfiles(Profile(TinStatusValues.Verified));
        var failed = _host.Responses.Failed<BowlerAddressResponse>(status);
        _host.Bowlers.Setup(x => x.GetBowlerAddressAsync(BowlerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(failed);

        // Act
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => _host.Bowlers.Verify(
            x => x.GetBowlerAddressAsync(BowlerId, It.IsAny<CancellationToken>()), Times.Once));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".mgmt-note-bad[role=alert]")
            .Count(note => note.TextContent.Contains("The address could not be loaded.", StringComparison.Ordinal))
            .ShouldBe(alerts));
        cut.FindAll("section[aria-label=Address]").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Trying a send again should say when it was queued or why it was not")]
    [InlineData(HttpStatusCode.NoContent, null, TestDisplayName = "Queued")]
    [InlineData(HttpStatusCode.Conflict, "Already queued.", TestDisplayName = "Conflict")]
    [InlineData(HttpStatusCode.InternalServerError, "may or may not have been queued", TestDisplayName = "Unknown")]
    public async Task Resend_ShouldReport(HttpStatusCode status, string? expected)
    {
        // Arrange
        _host.SetupProfiles(Profile(TinStatusValues.Verified));
        SetupAddresses(SendFailed(), Verified());
        _host.Bowlers.Setup(x => x.ResendBowlerAddressAsync(BowlerId, It.IsAny<CancellationToken>()))
            .Returns(async () => status == HttpStatusCode.NoContent
                ? _host.Responses.Accepted()
                : await _host.Responses.ProblemWriteAsync(status, "Already queued."));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => Button(cut, "Try again"));

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        if (expected is null)
        {
            await cut.WaitForAssertionAsync(() => _host.Toasts.Current.ShouldNotBeNull().Title.ShouldBe("Send queued"));
        }
        else
        {
            await cut.WaitForAssertionAsync(() => cut.Find("section[aria-label=Address]").TextContent.ShouldContain(expected));
        }
    }

    [Fact(DisplayName = "The box should be headed Address and offer no Skip")]
    public async Task Panel_ShouldShowHeadingAndNoSkip()
    {
        // Arrange
        _host.SetupProfiles(Profile(TinStatusValues.Verified));
        SetupAddresses(Unverified());
        SetupLookUpAndSave(HttpStatusCode.Conflict);
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => Button(cut, "Look up"));

        // Act
        await LookUpAsync(cut);
        await cut.WaitForAssertionAsync(() => Button(cut, "Save"));

        // Assert
        cut.Find("section[aria-label=Address] h2").TextContent.ShouldBe("Address");
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == "Skip");
    }
}
