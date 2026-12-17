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
}
