using System.Net;

using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;
using Neba.Website.Server.Components;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesPrizeFundSaveTests : IDisposable
{
    private readonly SeriesPrizeFundHost _host = new();

    public void Dispose() => _host.Dispose();

    private IRenderedComponent<SeriesPrizeFund> Render()
    {
        _host.SetupSeries();
        _host.SetupFund(PrizeFundResponseFactory.Create(
            version: 7, expectedPositionCount: 3, positions: [PrizeFundRowResponseFactory.Create(1, 1000m)]));

        return _host.Render();
    }

    private static void Type(IRenderedComponent<SeriesPrizeFund> cut, string position, string text)
        => cut.Find($"input[aria-label='Amount for {position}']").Input(text);

    private static bool IsDirty(IRenderedComponent<SeriesPrizeFund> cut)
        => cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;

    [Fact(DisplayName = "Save should send the set amounts with the Version, leave blanks out and return to the Series")]
    public async Task Save_ShouldSendSetAmounts()
    {
        // Arrange
        var cut = Render();
        var requests = _host.SetupSave(_host.NoContent());
        Type(cut, "2nd", "0");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        var request = requests.Single();
        request.PrizeFund.Version.ShouldBe(7);
        request.PrizeFund.Amounts.Select(a => (a.Position, a.Amount)).ShouldBe([(1, 1000m), (2, 0m)]);
        IsDirty(cut).ShouldBeFalse();
        _host.Navigation.Uri.ShouldEndWith("/series/" + SeriesPrizeFundHost.SeriesId);
    }

    [Fact(DisplayName = "Typing should mark the page dirty")]
    public void Typing_ShouldMarkDirty()
    {
        // Arrange
        var cut = Render();
        var before = IsDirty(cut);

        // Act
        Type(cut, "2nd", "5");

        // Assert
        before.ShouldBeFalse();
        IsDirty(cut).ShouldBeTrue();
    }

    [Fact(DisplayName = "Save should send nothing while an amount is invalid")]
    public async Task Save_ShouldNotSend_WhenInvalid()
    {
        // Arrange
        var cut = Render();
        Type(cut, "2nd", "1.005");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Markup.ShouldContain("Use at most two decimals.");
        _host.Api.Verify(
            x => x.EditPrizeFundAsync(It.IsAny<string>(), It.IsAny<Neba.Api.Contracts.Series.EditPrizeFund.EditPrizeFundRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "A conflict should keep what was typed, show the API text and offer a reload that asks first")]
    public async Task Save_ShouldKeepInput_OnConflict()
    {
        // Arrange
        var cut = Render();
        _host.SetupSave(await _host.RejectedAsync(HttpStatusCode.Conflict, "This Series changed after you loaded it."));
        Type(cut, "2nd", "25");

        // Act
        await cut.Find("form").SubmitAsync();
        await cut.Find("[data-testid='prize-fund-error'] button").ClickAsync();

        // Assert
        cut.Find("[data-testid='prize-fund-error']").TextContent.ShouldContain("This Series changed after you loaded it.");
        cut.Find("input[aria-label='Amount for 2nd']").GetAttribute("value").ShouldBe("25");
        IsDirty(cut).ShouldBeTrue();
        cut.Markup.ShouldContain("Reloading replaces what you typed");
    }

    [Fact(DisplayName = "A server failure should keep the page and show a toast")]
    public async Task Save_ShouldToast_OnFailure()
    {
        // Arrange
        var cut = Render();
        _host.SetupSave(await _host.RejectedAsync(HttpStatusCode.InternalServerError, "Boom."));
        Type(cut, "2nd", "25");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _host.Toasts.Current!.Title.ShouldBe("Save Failed");
        cut.FindAll("[data-testid='prize-fund-error']").ShouldBeEmpty();
        IsDirty(cut).ShouldBeTrue();
    }
}
