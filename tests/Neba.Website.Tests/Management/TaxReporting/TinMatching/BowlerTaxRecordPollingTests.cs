using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxProfile;
using Neba.TestFactory.Attributes;

using static Neba.Website.Tests.Management.TaxReporting.TinMatching.BowlerTaxRecordHost;

namespace Neba.Website.Tests.Management.TaxReporting.TinMatching;

[UnitTest]
[Component("Website.Management.TinMatching")]
public sealed class BowlerTaxRecordPollingTests : IDisposable
{
    private readonly BowlerTaxRecordHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "A pending record should re-read, toast once when the status changes, then stop")]
    public async Task Poll_ShouldToastAndStop_WhenStatusChanges()
    {
        // Arrange
        _host.SetupProfiles(
            Profile(TinStatusValues.Pending), Profile(TinStatusValues.Verified, NameOwnerValues.Website));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("Waiting for TaxBandits."));
        var toasts = 0;
        _host.Toasts.OnChange += () => toasts += _host.Toasts.Current is null ? 0 : 1;

        // Act
        _host.Time.Advance(TimeSpan.FromSeconds(5));
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldNotContain("Waiting for TaxBandits."));
        _host.Time.Advance(TimeSpan.FromMinutes(10));

        // Assert
        toasts.ShouldBe(1);
        _host.ProfileCalls.ShouldBe(2);
    }

    [Fact(DisplayName = "A re-read that finds no bowler should say not found and stop")]
    public async Task Poll_ShouldShowNotFound_WhenBowlerIsGone()
    {
        // Arrange
        _host.Api.SetupSequence(x => x.GetTaxProfileAsync(BowlerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(Profile(TinStatusValues.Pending)))
            .ReturnsAsync(_host.Responses.Failed<TaxProfileResponse>(System.Net.HttpStatusCode.NotFound));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("Waiting for TaxBandits."));

        // Act
        _host.Time.Advance(TimeSpan.FromSeconds(5));
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("Bowler not found."));
        _host.Time.Advance(TimeSpan.FromMinutes(5));

        // Assert
        _host.Api.Verify(x => x.GetTaxProfileAsync(BowlerId, It.IsAny<CancellationToken>()), Times.Exactly(2));
        _host.Toasts.Current.ShouldBeNull();
    }

    [Fact(DisplayName = "After two minutes the re-read should slow to once a minute")]
    public async Task Poll_ShouldSlowDown_AfterTwoMinutes()
    {
        // Arrange
        _host.SetupProfiles(Profile(TinStatusValues.Pending));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => _host.ProfileCalls.ShouldBe(1));

        for (var tick = 1; tick <= 24; tick++)
        {
            _host.Time.Advance(TimeSpan.FromSeconds(5));
            await cut.WaitForAssertionAsync(() => _host.ProfileCalls.ShouldBe(tick + 1));
        }

        // Act
        _host.Time.Advance(TimeSpan.FromSeconds(59));
        var before = _host.ProfileCalls;
        _host.Time.Advance(TimeSpan.FromSeconds(1));

        // Assert
        before.ShouldBe(25);
        await cut.WaitForAssertionAsync(() => _host.ProfileCalls.ShouldBe(26));
    }

    [Fact(DisplayName = "A removed page should stop re-reading")]
    public async Task Poll_ShouldStop_WhenDisposed()
    {
        // Arrange
        _host.SetupProfiles(Profile(TinStatusValues.Pending));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => _host.ProfileCalls.ShouldBe(1));

        // Act
        await _host.Ctx.DisposeComponentsAsync();
        _host.Time.Advance(TimeSpan.FromMinutes(5));

        // Assert
        _host.ProfileCalls.ShouldBe(1);
    }
}