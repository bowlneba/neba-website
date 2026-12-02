using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.Series.GetSeriesAdvancement;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;
using Neba.Website.Server.Components;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesFinalePanelTests : IDisposable
{
    private const string Panel = "[data-testid='series-finale-panel']";
    private const string ReplaceSave = "[data-testid='replace-save']";

    private readonly SeriesDetailHost _host = new();

    public void Dispose() => _host.Dispose();

    // A two-bowler Finale after an Official Placement Round; positions 3 and 4 are below the cut, 3 is paid.
    private static SeriesAdvancementResponse Finale(
        string placementStatus = "Official", bool placement = true, bool canReplace = true, bool isStale = false,
        bool finOneCanBeChosen = true, bool annCanBeChosen = true, bool boCanBeChosen = true)
        => SeriesAdvancementResponseFactory.Create(
            version: 9,
            stages: placement
                ? [StageAdvancementResponseFactory.Create(stageId: "p1", order: 1, kind: "Placement", status: placementStatus, isStale: isStale)]
                : [StageAdvancementResponseFactory.Create(stageId: "q1", order: 1, status: "Official")],
            positions: placement
                ?
                [
                    SeriesPositionResponseFactory.Create(
                        bowlerId: "f1", bowlerName: "Fin One", position: 1, isFinalist: true, settledBy: "Finale", canBeChosen: finOneCanBeChosen),
                    SeriesPositionResponseFactory.Create(
                        bowlerId: "f2", bowlerName: "Fin Two", position: 2, isFinalist: true, computedPosition: 3, settledBy: "Finale"),
                    SeriesPositionResponseFactory.Create(
                        bowlerId: "b3", bowlerName: "Ann Three", position: 3, isFinalist: false, paidAmount: 200m, canBeChosen: annCanBeChosen),
                    SeriesPositionResponseFactory.Create(
                        bowlerId: "b4", bowlerName: "Bo Four", position: 4, isFinalist: false, canBeChosen: boCanBeChosen),
                ]
                : [],
            finale: AdvancementFinaleResponseFactory.Create(2, canReplace: canReplace, canEnterOrder: true));

    private IRenderedComponent<SeriesDetail> RenderAs(Action signIn, SeriesAdvancementResponse advancement)
    {
        signIn();
        _host.SetupDetailFor(advancement);
        _host.SetupAdvancement(advancement);
        return _host.Render();
    }

    private static Task ReplaceAsync(IRenderedComponent<SeriesDetail> cut, string name)
        => cut.Find($"button[aria-label='Replace {name}']").ClickAsync();

    [Fact(DisplayName = "The Finale panel should list the finalists in seed order, marking a replacement")]
    public void Panel_ShouldListFinalists()
    {
        // Arrange & Act
        var cut = RenderAs(_host.SignInAsManager, Finale());

        // Assert
        var rows = cut.FindAll(Panel + " tbody tr");
        rows.Count.ShouldBe(2);
        rows[0].TextContent.ShouldContain("Fin One");
        rows[0].TextContent.ShouldNotContain("Replacement");
        rows[1].TextContent.ShouldContain("Replacement");
        cut.Find("[data-testid='finale-status']").TextContent.ShouldBe("No finishing order");
        cut.FindAll("button[aria-label^='Replace ']").Count.ShouldBe(2);
        cut.FindAll(".series-finale").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Replace should show only to a Series.ManageFinale holder while a replacement is allowed")]
    [InlineData(true, false, TestDisplayName = "no Series.ManageFinale")]
    [InlineData(false, true, TestDisplayName = "replacement not allowed")]
    public void Panel_ShouldHideReplace(bool editorOnly, bool managerButNotAllowed)
    {
        // Arrange
        Action signIn = editorOnly ? _host.SignInAsEditorWithoutMakeOfficial : _host.SignInAsManager;

        // Act
        var cut = RenderAs(signIn, Finale(canReplace: !managerButNotAllowed));

        // Assert
        cut.FindAll(Panel).Count.ShouldBe(1);
        cut.FindAll("button[aria-label^='Replace ']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Before the Placement Round is Official the public Finale card stays and there is no panel")]
    public void Panel_ShouldWaitForOfficialPlacement()
    {
        // Arrange & Act
        var cut = RenderAs(_host.SignInAsManager, Finale(placementStatus: "Computed"));

        // Assert
        cut.FindAll(Panel).ShouldBeEmpty();
        cut.FindAll(".series-finale").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A Finale with no Placement tournament should say why nothing can be run")]
    public void Panel_ShouldExplain_WithoutPlacementStage()
    {
        // Arrange & Act
        var cut = RenderAs(_host.SignInAsManager, Finale(placement: false));

        // Assert
        cut.Find(Panel).TextContent.ShouldContain("need a Placement tournament");
    }

    [Fact(DisplayName = "A stale Placement Round should warn that it must be recomputed first")]
    public void Panel_ShouldWarn_WhenPlacementIsStale()
    {
        // Arrange & Act
        var cut = RenderAs(_host.SignInAsManager, Finale(isStale: true));

        // Assert
        cut.Find(Panel).TextContent.ShouldContain("The Placement round is out of date.");
    }

    [Fact(DisplayName = "Replace should pre-select the best non-finalist, say what moves and send both bowlers with the Version")]
    public async Task Replace_ShouldSendSwap()
    {
        // Arrange
        var requests = _host.SetupReplaceFinalist(_host.NoContent());
        var advancement = Finale();
        var cut = RenderAs(_host.SignInAsManager, advancement);
        await ReplaceAsync(cut, "Fin Two");
        var effect = cut.Find("[data-testid='replace-effect']").TextContent;

        // Act
        await cut.Find(ReplaceSave).ClickAsync();

        // Assert
        effect.ShouldContain("Ann Three takes 2nd and goes to the Finale.");
        effect.ShouldContain("The $200 saved payout for 3rd moves to Fin Two.");
        var request = requests.ShouldHaveSingleItem();
        request.Replacement.Version.ShouldBe(9);
        request.Replacement.OutgoingBowlerId.ShouldBe("f2");
        request.Replacement.IncomingBowlerId.ShouldBe("b3");
        _host.Toasts.Current!.Message.ShouldBe("Finalist replaced.");
        cut.FindAll(ReplaceSave).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Replace should leave a bowler who cannot be chosen out and pre-select the next one")]
    public async Task Replace_ShouldSkipBowlerWhoCannotBeChosen()
    {
        // Arrange
        var requests = _host.SetupReplaceFinalist(_host.NoContent());
        var cut = RenderAs(_host.SignInAsManager, Finale(annCanBeChosen: false));
        await ReplaceAsync(cut, "Fin Two");
        await cut.InvokeAsync(() => cut.Find("#finale-incoming").TriggerEvent("onfocus", new FocusEventArgs()));
        var options = cut.FindAll(".finale-replace .neba-autocomplete-option").Select(o => o.TextContent.Trim()).ToList();

        // Act
        await cut.Find(ReplaceSave).ClickAsync();

        // Assert
        options.ShouldBe(["Bo Four (4th)"]);
        requests.ShouldHaveSingleItem().Replacement.IncomingBowlerId.ShouldBe("b4");
    }

    [Fact(DisplayName = "Replace should say so when no bowler below the cut can be chosen")]
    public async Task Replace_ShouldExplain_WhenNoCandidateCanBeChosen()
    {
        // Arrange
        var cut = RenderAs(_host.SignInAsManager, Finale(annCanBeChosen: false, boCanBeChosen: false));

        // Act
        await ReplaceAsync(cut, "Fin Two");

        // Assert
        cut.Find("[data-testid='replace-none']").TextContent.ShouldBe("No bowler below the cut can be chosen.");
        cut.Find(ReplaceSave).HasAttribute("disabled").ShouldBeTrue();
    }

    [Theory(DisplayName = "Replace should offer the swap back only when the outgoing finalist can be chosen again")]
    [InlineData(true, TestDisplayName = "can be chosen")]
    [InlineData(false, TestDisplayName = "cannot be chosen")]
    public async Task Replace_ShouldOfferUndo_OnlyWhenOutgoingCanBeChosen(bool canBeChosen)
    {
        // Arrange
        var cut = RenderAs(_host.SignInAsManager, Finale(finOneCanBeChosen: canBeChosen));

        // Act
        await ReplaceAsync(cut, "Fin One");

        // Assert
        cut.Find("[data-testid='replace-effect']").TextContent
            .Contains("Swap the same two back to undo this.", StringComparison.Ordinal).ShouldBe(canBeChosen);
    }

    [Fact(DisplayName = "A 422 should stay in the Replace pop-up with the API's reason")]
    public async Task Replace_ShouldKeepModal_OnValidationError()
    {
        // Arrange
        _host.SetupReplaceFinalist(await _host.RejectedWriteAsync(HttpStatusCode.UnprocessableEntity, "No such bowler."));
        var cut = RenderAs(_host.SignInAsManager, Finale());
        await ReplaceAsync(cut, "Fin One");

        // Act
        await cut.Find(ReplaceSave).ClickAsync();

        // Assert
        cut.Markup.ShouldContain("No such bowler.");
        cut.FindAll(ReplaceSave).Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A 422 should reload the Series and move the pick off a bowler who can no longer be chosen")]
    public async Task Replace_ShouldReloadAndMovePick_OnValidationError()
    {
        // Arrange
        var requests = _host.SetupReplaceFinalist(
            await _host.RejectedWriteAsync(HttpStatusCode.UnprocessableEntity, "This bowler cannot be chosen."));
        _host.SignInAsManager();
        _host.SetupDetailFor(Finale());
        _host.SetupAdvancementSequence(Finale(), Finale(annCanBeChosen: false));
        var cut = _host.Render();
        await ReplaceAsync(cut, "Fin Two");
        await cut.Find(ReplaceSave).ClickAsync();

        // Act
        await cut.Find(ReplaceSave).ClickAsync();

        // Assert
        cut.Markup.ShouldContain("This bowler cannot be chosen.");
        requests.Select(r => r.Replacement.IncomingBowlerId).ShouldBe(["b3", "b4"]);
    }

    [Fact(DisplayName = "Cancel should close an unchanged Replace pop-up at once, and ask after another bowler was chosen")]
    public async Task Replace_ShouldAskBeforeDiscarding()
    {
        // Arrange
        var cut = RenderAs(_host.SignInAsManager, Finale());
        await ReplaceAsync(cut, "Fin One");
        await cut.FindAll(".finale-replace button").Single(b => b.TextContent.Trim() == "Cancel").ClickAsync();
        var closedAtOnce = cut.FindAll(ReplaceSave).Count == 0;
        await ReplaceAsync(cut, "Fin One");
        var picker = cut.FindComponent<NebaAutocomplete<string, PositionViewModel>>();
        await cut.InvokeAsync(() => picker.Instance.ValueChanged.InvokeAsync("b4"));

        // Act
        await cut.FindAll(".finale-replace button").Single(b => b.TextContent.Trim() == "Cancel").ClickAsync();

        // Assert
        closedAtOnce.ShouldBeTrue();
        cut.Markup.ShouldContain("Discard changes?");
        cut.FindAll(ReplaceSave).Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Discarding a chosen replacement should close the pop-up")]
    public async Task Replace_ShouldClose_AfterDiscard()
    {
        // Arrange
        var cut = RenderAs(_host.SignInAsManager, Finale());
        await ReplaceAsync(cut, "Fin One");
        var picker = cut.FindComponent<NebaAutocomplete<string, PositionViewModel>>();
        await cut.InvokeAsync(() => picker.Instance.ValueChanged.InvokeAsync("b4"));
        await cut.FindAll(".finale-replace button").Single(b => b.TextContent.Trim() == "Cancel").ClickAsync();

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        cut.FindAll(ReplaceSave).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Once an order is entered, Replace should still open the pop-up for that finalist")]
    public async Task Replace_ShouldBeOffered_AfterAnOrderIsEntered()
    {
        // Arrange
        var advancement = Finale();
        var cut = RenderAs(_host.SignInAsManager, advancement with
        {
            Positions = [.. advancement.Positions.Select(p => p.IsFinalist == true ? p with { FinalePosition = p.Position } : p)],
        });

        // Act
        await cut.FindAll("button.series-finale-panel__link").Single(b => b.TextContent.Trim() == "Replace Fin One").ClickAsync();

        // Assert
        cut.FindAll(ReplaceSave).Count.ShouldBe(1);
    }
}