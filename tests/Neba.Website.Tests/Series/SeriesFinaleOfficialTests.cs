using Bunit;

using Neba.Api.Contracts.Series.GetSeriesAdvancement;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesFinaleOfficialTests : IDisposable
{
    private const string OrderButton = "[data-testid='finale-order']";
    private const string OrderSave = "[data-testid='order-save']";
    private const string MarkButton = "[data-testid='finale-mark-official']";
    private const string ConfirmButton = ".confirm-action-modal-confirm";

    private static readonly DateTimeOffset OfficialAt = new(2025, 9, 27, 20, 0, 0, TimeSpan.Zero);

    private readonly SeriesDetailHost _host = new();

    public void Dispose() => _host.Dispose();

    // A two-bowler Finale after an Official Placement Round.
    private static SeriesAdvancementResponse Finale(bool entered = false, bool official = false)
        => SeriesAdvancementResponseFactory.Create(
            version: 9,
            stages: [StageAdvancementResponseFactory.Create(stageId: "p1", order: 1, kind: "Placement", status: "Official")],
            positions:
            [
                SeriesPositionResponseFactory.Create(
                    bowlerId: "f1", bowlerName: "Fin One", position: 1, isFinalist: true,
                    finalePosition: entered ? 2 : null, settledBy: "Finale", prizeAmount: entered ? 600m : 1000m, paidAmount: official ? 600m : null),
                SeriesPositionResponseFactory.Create(
                    bowlerId: "f2", bowlerName: "Fin Two", position: 2, isFinalist: true,
                    finalePosition: entered ? 1 : null, settledBy: "Finale", prizeAmount: entered ? 1000m : 600m, paidAmount: official ? 1000m : null),
            ],
            finale: AdvancementFinaleResponseFactory.Create(
                2, official ? OfficialAt : null, canEnterOrder: true, canMarkOfficial: entered && !official));

    private IRenderedComponent<SeriesDetail> RenderAs(Action signIn, SeriesAdvancementResponse advancement)
    {
        signIn();
        _host.SetupDetailFor(advancement);
        _host.SetupAdvancement(advancement);
        return _host.Render();
    }

    private static Task ChooseAsync(IRenderedComponent<SeriesDetail> cut, int place, string bowlerId)
        => cut.Find($"select#finale-place-{place}").ChangeAsync(new() { Value = bowlerId });

    [Fact(DisplayName = "The order pop-up should start empty, move a bowler already placed, and send first place first")]
    public async Task Order_ShouldSendFinishingOrder()
    {
        // Arrange
        var requests = _host.SetupFinaleOrder(_host.NoContent());
        var cut = RenderAs(_host.SignInAsManager, Finale());
        await cut.Find(OrderButton).ClickAsync();
        var startsDisabled = cut.Find(OrderSave).HasAttribute("disabled");
        await ChooseAsync(cut, 1, "f1");
        await ChooseAsync(cut, 2, "f1");
        var movedAway = cut.Find("select#finale-place-1").GetAttribute("value");
        await ChooseAsync(cut, 1, "f2");

        // Act
        await cut.Find(OrderSave).ClickAsync();

        // Assert
        startsDisabled.ShouldBeTrue();
        movedAway.ShouldBeEmpty();
        var request = requests.ShouldHaveSingleItem();
        request.FinishingOrder.Version.ShouldBe(9);
        request.FinishingOrder.BowlerIds.ShouldBe(["f2", "f1"]);
        request.FinishingOrder.ConfirmChangeOfficial.ShouldBeFalse();
        _host.Toasts.Current!.Message.ShouldBe("Finishing order saved.");
    }

    [Fact(DisplayName = "Changing an Official order should ask first, list the payouts it clears and send the confirmation")]
    public async Task Order_ShouldConfirm_WhenOfficial()
    {
        // Arrange
        var requests = _host.SetupFinaleOrder(_host.NoContent());
        var cut = RenderAs(_host.SignInAsManager, Finale(entered: true, official: true));
        await cut.Find(OrderButton).ClickAsync();
        await ChooseAsync(cut, 1, "f1");
        await ChooseAsync(cut, 2, "f2");
        await cut.Find(OrderSave).ClickAsync();
        var asked = cut.Markup.Contains("Change an official result?", StringComparison.Ordinal);
        var cleared = cut.FindAll("table[aria-label='Payouts to be cleared'] tbody tr").Count;
        var sentBeforeConfirm = requests.Count;

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        asked.ShouldBeTrue();
        cleared.ShouldBe(2);
        sentBeforeConfirm.ShouldBe(0);
        requests.ShouldHaveSingleItem().FinishingOrder.ConfirmChangeOfficial.ShouldBeTrue();
    }

    [Fact(DisplayName = "Mark Finale official should list the finalists' payouts, name the Champion and send the Version")]
    public async Task MarkFinale_ShouldConfirmAndSend()
    {
        // Arrange
        var requests = _host.SetupMakeFinaleOfficial(_host.NoContent());
        var cut = RenderAs(_host.SignInAsManager, Finale(entered: true));
        await cut.Find(MarkButton).ClickAsync();
        var message = cut.Markup;
        var rows = cut.FindAll("table[aria-label='Payout amounts'] tbody tr").Select(r => r.TextContent).ToList();

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        message.ShouldContain("Mark the Finale official?");
        message.ShouldContain("Fin Two becomes the Series Champion.");
        rows[0].ShouldContain("Fin Two");
        var request = requests.ShouldHaveSingleItem();
        request.Official.Version.ShouldBe(9);
        request.Official.Amounts.ShouldBeNull();
        _host.Toasts.Current!.Message.ShouldBe("Finale marked official. 2 payouts saved.");
    }

    [Fact(DisplayName = "A Tournament Director should enter the order and mark the Finale, without changing amounts")]
    public async Task Finale_ShouldBeAvailableToTournamentDirector()
    {
        // Arrange
        var cut = RenderAs(_host.SignInAsTournamentDirector, Finale(entered: true));
        var orderButtons = cut.FindAll(OrderButton).Count;

        // Act
        await cut.Find(MarkButton).ClickAsync();

        // Assert
        orderButtons.ShouldBe(1);
        cut.FindAll(".payout-list input").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Mark Finale official should not show before an order is entered or once the Finale is Official")]
    public void MarkFinale_ShouldHide_WhenNotAvailable()
    {
        // Arrange & Act
        var none = RenderAs(_host.SignInAsManager, Finale());

        // Assert
        none.FindAll(MarkButton).ShouldBeEmpty();
        none.Find(OrderButton).TextContent.Trim().ShouldBe("Enter finishing order");
    }

    [Fact(DisplayName = "Cancel should ask before discarding a changed order")]
    public async Task Order_ShouldAskBeforeDiscarding()
    {
        // Arrange
        var cut = RenderAs(_host.SignInAsManager, Finale());
        await cut.Find(OrderButton).ClickAsync();
        await ChooseAsync(cut, 1, "f1");

        // Act
        await cut.FindAll("button").Last(b => b.TextContent.Trim() == "Cancel").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Discard changes?");
        cut.FindAll(OrderSave).Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Discarding a changed order should close the pop-up")]
    public async Task Order_ShouldClose_AfterDiscard()
    {
        // Arrange
        var cut = RenderAs(_host.SignInAsManager, Finale());
        await cut.Find(OrderButton).ClickAsync();
        await ChooseAsync(cut, 1, "f1");
        await cut.FindAll("button").Last(b => b.TextContent.Trim() == "Cancel").ClickAsync();

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        cut.FindAll(OrderSave).ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed save should stay in the order pop-up with the API's reason")]
    public async Task Order_ShouldKeepModal_OnFailure()
    {
        // Arrange
        _host.SetupFinaleOrder(_host.FailedWrite(System.Net.HttpStatusCode.InternalServerError));
        var cut = RenderAs(_host.SignInAsManager, Finale());
        await cut.Find(OrderButton).ClickAsync();
        await ChooseAsync(cut, 1, "f1");
        await ChooseAsync(cut, 2, "f2");

        // Act
        await cut.Find(OrderSave).ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Couldn't save the order");
        cut.FindAll(OrderSave).Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A failed Mark Finale official should stay in the confirmation with the reason")]
    public async Task MarkFinale_ShouldKeepDialog_OnFailure()
    {
        // Arrange
        _host.SetupMakeFinaleOfficial(await _host.RejectedWriteAsync(System.Net.HttpStatusCode.UnprocessableEntity, "Not yet."));
        var cut = RenderAs(_host.SignInAsManager, Finale(entered: true));
        await cut.Find(MarkButton).ClickAsync();

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Not yet.");
        cut.FindAll(ConfirmButton).Count.ShouldBe(1);
    }
}