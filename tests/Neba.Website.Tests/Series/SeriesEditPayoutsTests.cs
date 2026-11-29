using System.Net;

using Bunit;

using Neba.Api.Contracts.Series.EditPayouts;
using Neba.Api.Contracts.Series.GetSeriesAdvancement;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesEditPayoutsTests : IDisposable
{
    private const string EditButton = ".series-detail__edit-payouts";
    private const string Save = "[data-testid='edit-payouts-save']";

    private readonly SeriesDetailHost _host = new();

    public void Dispose() => _host.Dispose();

    // An Official Placement Round with no Finale: two positions, both paid.
    private static SeriesAdvancementResponse Paid(decimal? secondPaid = 150m)
        => SeriesAdvancementResponseFactory.Create(
            version: 12,
            stages: [StageAdvancementResponseFactory.Create(stageId: "p1", order: 1, kind: "Placement", status: "Official")],
            positions:
            [
                SeriesPositionResponseFactory.Create(bowlerId: "b1", bowlerName: "Ann One", position: 1, prizeAmount: 200m, paidAmount: 200m),
                SeriesPositionResponseFactory.Create(bowlerId: "b2", bowlerName: "Bo Two", position: 2, prizeAmount: 150m, paidAmount: secondPaid),
            ]);

    private IRenderedComponent<SeriesDetail> RenderAs(Action signIn, SeriesAdvancementResponse? advancement = null)
    {
        advancement ??= Paid();
        signIn();
        _host.SetupDetailFor(advancement);
        _host.SetupAdvancement(advancement);
        return _host.Render();
    }

    private static Task TypeAsync(IRenderedComponent<SeriesDetail> cut, string text)
        => cut.Find("input[aria-label='Amount for 2nd, Bo Two']").InputAsync(new() { Value = text });

    [Fact(DisplayName = "The Official Placement card should open on load with the standings and the total paid")]
    public void Standings_ShouldShowInPlacementCard()
    {
        // Arrange & Act
        var cut = RenderAs(_host.SignInAsManager);

        // Assert
        var card = SeriesDetailHost.Card(cut, "p1");
        card.QuerySelector("[data-testid='standings-group']")!.TextContent.ShouldContain("All positions");
        card.QuerySelector(".series-detail__sum")!.TextContent.ShouldContain("Total paid");
        card.QuerySelector(".series-detail__sum")!.TextContent.ShouldContain("$350");
        card.QuerySelector("[data-testid='stage-positions']").ShouldBeNull();
    }

    [Fact(DisplayName = "A Tournament Director should see the amounts but neither Edit payouts nor the prize fund link")]
    public void Standings_ShouldBeReadOnly_ForTournamentDirector()
    {
        // Arrange & Act
        var cut = RenderAs(_host.SignInAsTournamentDirector);

        // Assert
        SeriesDetailHost.Card(cut, "p1").TextContent.ShouldContain("$200");
        cut.FindAll(EditButton).ShouldBeEmpty();
        cut.FindAll("a[href$='/prize-fund']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Edit payouts should start from what was paid and send only the changed amounts with the Version")]
    public async Task EditPayouts_ShouldSendChanges()
    {
        // Arrange
        var requests = _host.SetupEditPayouts(_host.NoContent());
        var cut = RenderAs(_host.SignInAsManager);
        await cut.Find(EditButton).ClickAsync();
        var disabledBefore = cut.Find(Save).HasAttribute("disabled");
        await TypeAsync(cut, "175");
        var disabledAfter = cut.Find(Save).HasAttribute("disabled");

        // Act
        await cut.Find(Save).ClickAsync();

        // Assert
        disabledBefore.ShouldBeTrue();
        disabledAfter.ShouldBeFalse();
        var request = requests.ShouldHaveSingleItem();
        request.Payouts.Version.ShouldBe(12);
        request.Payouts.Amounts.Select(a => (a.Position, a.Amount)).ShouldBe([(2, 175m)]);
        _host.Toasts.Current!.Message.ShouldBe("Payouts saved.");
        cut.FindAll(Save).ShouldBeEmpty();
    }

    [Fact(DisplayName = "A 422 should stay in Edit payouts with the API's reason")]
    public async Task EditPayouts_ShouldKeepModal_OnValidationError()
    {
        // Arrange
        _host.SetupEditPayouts(await _host.RejectedWriteAsync(HttpStatusCode.UnprocessableEntity, "Not allowed."));
        var cut = RenderAs(_host.SignInAsManager);
        await cut.Find(EditButton).ClickAsync();
        await TypeAsync(cut, "175");

        // Act
        await cut.Find(Save).ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Not allowed.");
        cut.FindAll(Save).Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Cancel should ask before discarding a changed amount")]
    public async Task EditPayouts_ShouldAskBeforeDiscarding()
    {
        // Arrange
        var cut = RenderAs(_host.SignInAsManager);
        await cut.Find(EditButton).ClickAsync();
        await TypeAsync(cut, "175");

        // Act
        await cut.FindAll("button").Last(b => b.TextContent.Trim() == "Cancel").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Discard changes?");
        cut.FindAll(Save).Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A failed save should stay in Edit payouts with the typed amount")]
    public async Task EditPayouts_ShouldKeepModal_OnServerError()
    {
        // Arrange
        _host.SetupEditPayouts(_host.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = RenderAs(_host.SignInAsManager);
        await cut.Find(EditButton).ClickAsync();
        await TypeAsync(cut, "175");

        // Act
        await cut.Find(Save).ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Couldn't save the payouts");
        cut.Find("input[aria-label='Amount for 2nd, Bo Two']").GetAttribute("value").ShouldBe("175");
    }

    [Fact(DisplayName = "Edit payouts should close at once when unchanged, and after Discard when changed")]
    public async Task EditPayouts_ShouldClose_AfterDiscardOrWhenUnchanged()
    {
        // Arrange
        var cut = RenderAs(_host.SignInAsManager);
        await cut.Find(EditButton).ClickAsync();
        await cut.FindAll("button").Last(b => b.TextContent.Trim() == "Cancel").ClickAsync();
        var closedAtOnce = cut.FindAll(Save).Count == 0;
        await cut.Find(EditButton).ClickAsync();
        await TypeAsync(cut, "175");
        await cut.FindAll("button").Last(b => b.TextContent.Trim() == "Cancel").ClickAsync();

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        closedAtOnce.ShouldBeTrue();
        cut.FindAll(Save).ShouldBeEmpty();
    }
}