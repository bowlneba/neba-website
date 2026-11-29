using System.Net;

using Bunit;

using Neba.Api.Contracts.Series.GetSeriesAdvancement;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesMakeOfficialTests : IDisposable
{
    private const string ConfirmButton = ".confirm-action-modal-confirm";
    private const string CancelButton = ".confirm-action-modal-cancel";
    private const string MakeOfficialButton = "[data-testid='stage-make-official']";

    private readonly SeriesDetailHost _host = new();

    public void Dispose() => _host.Dispose();

    /// <summary>Stage 1 is ready to mark Official. Stage 2 waits on it. The Placement Stage never shows the button.</summary>
    private static SeriesAdvancementResponse Ready(int version = 7)
        => SeriesAdvancementResponseFactory.Create(
            version: version,
            stages:
            [
                StageAdvancementResponseFactory.Create(stageId: "q1", order: 1, status: "Computed", canMakeOfficial: true),
                StageAdvancementResponseFactory.Create(stageId: "s1", order: 2, kind: "Survivor", status: "Computed"),
                StageAdvancementResponseFactory.Create(stageId: "p1", order: 3, kind: "Placement", status: "Computed"),
            ]);

    private IRenderedComponent<SeriesDetail> RenderAs(Action signIn, SeriesAdvancementResponse? advancement = null)
    {
        advancement ??= Ready();
        signIn();
        _host.SetupDetailFor(advancement);
        _host.SetupAdvancement(advancement);
        return _host.Render();
    }

    private static Task MakeOfficialAsync(IRenderedComponent<SeriesDetail> cut, string stageId)
        => SeriesDetailHost.Card(cut, stageId).QuerySelector(MakeOfficialButton)!.ClickAsync();

    // ---- Who sees the button ----

    [Fact(DisplayName = "Should show Mark official only on the Stage that is ready, for a Manager")]
    public void Button_ShouldShowOnlyOnReadyStage_ForManager()
    {
        // Arrange

        // Act
        var cut = RenderAs(_host.SignInAsManager);

        // Assert
        var button = SeriesDetailHost.Card(cut, "q1").QuerySelector(MakeOfficialButton)!;
        button.TextContent.Trim().ShouldBe("Mark official");
        button.GetAttribute("aria-label").ShouldBe("Mark the 1st tournament official");
        SeriesDetailHost.Card(cut, "s1").QuerySelector(MakeOfficialButton).ShouldBeNull();
        SeriesDetailHost.Card(cut, "p1").QuerySelector(MakeOfficialButton).ShouldBeNull();
        cut.FindAll(MakeOfficialButton).Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should show the season rail and Mark official, but no Recompute or Pick squad, for a Tournament Director")]
    public void Button_ShouldShow_ForTournamentDirector_WithoutEditActions()
    {
        // Arrange

        // Act
        var cut = RenderAs(_host.SignInAsTournamentDirector);

        // Assert
        cut.FindAll("[data-testid='series-progress']").Count.ShouldBe(1);
        cut.FindAll(MakeOfficialButton).Count.ShouldBe(1);
        cut.FindAll("[data-testid='stage-recompute']").ShouldBeEmpty();
        cut.FindAll("[data-testid='stage-pick-squad']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should not show Mark official to an editor without Series.MakeStageOfficial")]
    public void Button_ShouldNotShow_WithoutMakeStageOfficial()
    {
        // Arrange

        // Act
        var cut = RenderAs(_host.SignInAsEditorWithoutMakeOfficial);

        // Assert
        cut.FindAll("[data-testid='stage-recompute']").ShouldNotBeEmpty();
        cut.FindAll(MakeOfficialButton).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show the public list, not the rail, and no Mark official button to a user without either permission")]
    public void Button_ShouldNotShow_ForPublicViewer()
    {
        // Arrange
        var advancement = Ready();
        _host.SignInWithoutEditSeries();
        _host.SetupDetailFor(advancement);

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll("[data-testid='series-progress']").ShouldBeEmpty();
        cut.FindAll(MakeOfficialButton).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should no longer show a Becomes official time on a Computed Stage")]
    public void Flags_ShouldNotShowDueTime()
    {
        // Arrange

        // Act
        var cut = RenderAs(_host.SignInAsManager);

        // Assert
        cut.FindAll("[data-testid='stage-flag-due']").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("Becomes official");
    }

    // ---- Confirmation and write ----

    [Fact(DisplayName = "Should open a confirmation naming the Stage and send nothing until the user confirms")]
    public async Task MakeOfficial_ShouldAskFirst()
    {
        // Arrange
        var requests = _host.SetupMakeOfficial("q1", _host.NoContent());
        var cut = RenderAs(_host.SignInAsManager);

        // Act
        await MakeOfficialAsync(cut, "q1");

        // Assert
        cut.Markup.ShouldContain("Mark the 1st tournament official?");
        cut.Markup.ShouldContain("public Series page");
        cut.FindAll(ConfirmButton).Count.ShouldBe(1);
        requests.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should send the Stage and the page Version on confirm, show a success toast and reload")]
    public async Task MakeOfficial_ShouldSendOnConfirm_AndReload()
    {
        // Arrange
        var requests = _host.SetupMakeOfficial("q1", _host.NoContent());
        var advancement = Ready(version: 7);
        var after = SeriesAdvancementResponseFactory.Create(
            version: 8,
            stages:
            [
                StageAdvancementResponseFactory.Create(stageId: "q1", order: 1, status: "Official"),
                StageAdvancementResponseFactory.Create(stageId: "s1", order: 2, kind: "Survivor", status: "Computed", canMakeOfficial: true),
                StageAdvancementResponseFactory.Create(stageId: "p1", order: 3, kind: "Placement", status: "Computed"),
            ]);
        _host.SignInAsManager();
        _host.SetupDetailFor(advancement);
        _host.SetupAdvancementSequence(advancement, after);
        var cut = _host.Render();
        await MakeOfficialAsync(cut, "q1");

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        var request = requests.ShouldHaveSingleItem();
        request.Id.ShouldBe(SeriesDetailHost.SeriesId);
        request.StageId.ShouldBe("q1");
        request.Official.Version.ShouldBe(7);
        _host.Toasts.Current.ShouldNotBeNull();
        _host.Toasts.Current.Message.ShouldBe("The 1st tournament is official.");
        cut.FindAll(ConfirmButton).ShouldBeEmpty();
        SeriesDetailHost.Card(cut, "q1").QuerySelector(MakeOfficialButton).ShouldBeNull();
        SeriesDetailHost.Card(cut, "s1").QuerySelector(MakeOfficialButton).ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should close the confirmation and send nothing on cancel")]
    public async Task MakeOfficial_ShouldSendNothing_OnCancel()
    {
        // Arrange
        var requests = _host.SetupMakeOfficial("q1", _host.NoContent());
        var cut = RenderAs(_host.SignInAsManager);
        await MakeOfficialAsync(cut, "q1");

        // Act
        await cut.Find(CancelButton).ClickAsync();

        // Assert
        cut.FindAll(ConfirmButton).ShouldBeEmpty();
        requests.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show the API's reason in a warning toast and reload when the Series changed (409)")]
    public async Task MakeOfficial_ShouldWarnAndReload_OnConflict()
    {
        // Arrange
        var rejected = await _host.RejectedWriteAsync(HttpStatusCode.Conflict, "Stage 1 must be official first.");
        _host.SetupMakeOfficial("q1", rejected);
        var advancement = Ready();
        _host.SignInAsManager();
        _host.SetupDetailFor(advancement);
        _host.SetupAdvancementSequence(advancement, advancement);
        var cut = _host.Render();
        await MakeOfficialAsync(cut, "q1");

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        _host.Toasts.Current.ShouldNotBeNull();
        _host.Toasts.Current.Title.ShouldBe("Series Changed");
        _host.Toasts.Current.Message.ShouldBe("Stage 1 must be official first.");
        cut.FindAll(ConfirmButton).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show an error toast and close the confirmation when the write fails")]
    public async Task MakeOfficial_ShouldShowErrorToast_OnFailure()
    {
        // Arrange
        _host.SetupMakeOfficial("q1", _host.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = RenderAs(_host.SignInAsManager);
        await MakeOfficialAsync(cut, "q1");

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        _host.Toasts.Current.ShouldNotBeNull();
        _host.Toasts.Current.Title.ShouldBe("Mark Official Failed");
        cut.FindAll(ConfirmButton).ShouldBeEmpty();
    }

    // ---- The Placement Round pays ----

    // Stages 1 and 2 Official, the Placement Stage ready, and positions 5 and 6 below the cut.
    private static SeriesAdvancementResponse PlacementReady(decimal? secondPrize = 150m)
        => SeriesAdvancementResponseFactory.Create(
            version: 7,
            stages:
            [
                StageAdvancementResponseFactory.Create(stageId: "q1", order: 1, status: "Official"),
                StageAdvancementResponseFactory.Create(stageId: "p1", order: 2, kind: "Placement", status: "Computed", canMakeOfficial: true),
            ],
            positions:
            [
                SeriesPositionResponseFactory.Create(bowlerId: "f1", bowlerName: "Fin Alist", position: 1, isFinalist: true, settledBy: "Finale", prizeAmount: 900m),
                SeriesPositionResponseFactory.Create(bowlerId: "b5", bowlerName: "Ann Five", position: 5, isFinalist: false, prizeAmount: 200m),
                SeriesPositionResponseFactory.Create(bowlerId: "b6", bowlerName: "Bo Six", position: 6, isFinalist: false, prizeAmount: secondPrize),
            ],
            finale: AdvancementFinaleResponseFactory.Create(finalistCount: 1));

    private async Task<IRenderedComponent<SeriesDetail>> OpenPlacementAsync(Action signIn, SeriesAdvancementResponse? advancement = null)
    {
        var cut = RenderAs(signIn, advancement ?? PlacementReady());
        await MakeOfficialAsync(cut, "p1");

        return cut;
    }

    private static Task TypeAsync(IRenderedComponent<SeriesDetail> cut, string position, string bowler, string text)
        => cut.Find($"input[aria-label='Amount for {position}, {bowler}']").InputAsync(new() { Value = text });

    [Fact(DisplayName = "The Placement confirmation should list only the positions this mark pays, with the prize amounts")]
    public async Task Placement_ShouldListSettledPositions()
    {
        // Arrange & Act
        var cut = await OpenPlacementAsync(_host.SignInAsManager);

        // Assert
        cut.Markup.ShouldContain("Mark the Placement round official?");
        cut.FindAll(".payout-list tbody tr").Count.ShouldBe(2);
        cut.Find("input[aria-label='Amount for 5th, Ann Five']").GetAttribute("value").ShouldBe("200");
        cut.Find("[data-testid='payout-total']").TextContent.ShouldBe("$350");
        cut.FindAll(".payout-list__warn").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Changing amounts should warn that the total differs and send only the changed amounts")]
    public async Task Placement_ShouldSendChangedAmounts()
    {
        // Arrange
        var requests = _host.SetupMakeOfficial("p1", _host.NoContent());
        var cut = await OpenPlacementAsync(_host.SignInAsManager);
        await TypeAsync(cut, "5th", "Ann Five", "225");
        var warning = cut.Find(".payout-list__warn").TextContent;

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        warning.ShouldBe("The prize fund has $350 for these positions. This is $25 more.");
        var request = requests.ShouldHaveSingleItem();
        request.Official.Version.ShouldBe(7);
        request.Official.Amounts!.Select(a => (a.Position, a.Amount)).ShouldBe([(5, 225m)]);
        _host.Toasts.Current!.Message.ShouldBe("Placement round marked official. 2 payouts saved.");
    }

    [Fact(DisplayName = "An unchanged confirmation should send no amounts")]
    public async Task Placement_ShouldSendNoAmounts_WhenUnchanged()
    {
        // Arrange
        var requests = _host.SetupMakeOfficial("p1", _host.NoContent());
        var cut = await OpenPlacementAsync(_host.SignInAsManager);

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        requests.ShouldHaveSingleItem().Official.Amounts.ShouldBeNull();
    }

    [Fact(DisplayName = "A Tournament Director should see the amounts without being able to change them")]
    public async Task Placement_ShouldBeReadOnly_ForTournamentDirector()
    {
        // Arrange & Act
        var cut = await OpenPlacementAsync(_host.SignInAsTournamentDirector);

        // Assert
        cut.FindAll(".payout-list input").ShouldBeEmpty();
        cut.Find(".payout-list").TextContent.ShouldContain("$200");
    }

    [Theory(DisplayName = "A missing prize amount should block the mark and say who can set it")]
    [InlineData(true, "Set it in the prize fund.", TestDisplayName = "payout manager gets the link")]
    [InlineData(false, "Ask an Admin, Webmaster or Manager to set it.", TestDisplayName = "director is told who to ask")]
    public async Task Placement_ShouldBlock_WhenAmountsAreMissing(bool canManagePayouts, string expected)
    {
        // Arrange
        Action signIn = canManagePayouts ? _host.SignInAsManager : _host.SignInAsTournamentDirector;

        // Act
        var cut = await OpenPlacementAsync(signIn, PlacementReady(secondPrize: null));

        // Assert
        var message = cut.Find("[data-testid='payout-missing']").TextContent;
        message.ShouldContain("No amount is set for 6th.");
        message.ShouldContain(expected);
        cut.Find(ConfirmButton).HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "Cancel should ask to discard a changed amount, and keep it when the viewer keeps editing")]
    public async Task Placement_ShouldAskBeforeDiscarding()
    {
        // Arrange
        var cut = await OpenPlacementAsync(_host.SignInAsManager);
        await TypeAsync(cut, "5th", "Ann Five", "225");

        // Act
        await cut.Find(CancelButton).ClickAsync();
        var asked = cut.Markup.Contains("Discard changes?", StringComparison.Ordinal);
        await cut.FindAll(CancelButton).Single(b => b.TextContent.Trim() == "Keep editing").ClickAsync();

        // Assert
        asked.ShouldBeTrue();
        cut.Find("input[aria-label='Amount for 5th, Ann Five']").GetAttribute("value").ShouldBe("225");
    }

    [Fact(DisplayName = "Cancel should close an unchanged confirmation at once")]
    public async Task Placement_ShouldCloseAtOnce_WhenUnchanged()
    {
        // Arrange
        var cut = await OpenPlacementAsync(_host.SignInAsManager);

        // Act
        await cut.Find(CancelButton).ClickAsync();

        // Assert
        cut.FindAll(ConfirmButton).ShouldBeEmpty();
        cut.Markup.ShouldNotContain("Discard changes?");
    }

    [Fact(DisplayName = "A 422 should stay in the confirmation with the API's reason")]
    public async Task Placement_ShouldKeepDialog_OnValidationError()
    {
        // Arrange
        _host.SetupMakeOfficial("p1", await _host.RejectedWriteAsync(HttpStatusCode.UnprocessableEntity, "Position 5 is not paid here."));
        var cut = await OpenPlacementAsync(_host.SignInAsManager);

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Position 5 is not paid here.");
        cut.FindAll(".payout-list").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "An amount that is not valid should disable Mark official until it is fixed")]
    public async Task Placement_ShouldDisableConfirm_WhenAmountInvalid()
    {
        // Arrange
        var cut = await OpenPlacementAsync(_host.SignInAsManager);
        await TypeAsync(cut, "5th", "Ann Five", "abc");
        var whileInvalid = cut.Find(ConfirmButton).HasAttribute("disabled");

        // Act
        await TypeAsync(cut, "5th", "Ann Five", "210");

        // Assert
        whileInvalid.ShouldBeTrue();
        cut.Find(ConfirmButton).HasAttribute("disabled").ShouldBeFalse();
    }

    [Fact(DisplayName = "A failed Placement mark should keep the typed amounts in the confirmation")]
    public async Task Placement_ShouldKeepTypedAmounts_OnServerError()
    {
        // Arrange
        _host.SetupMakeOfficial("p1", _host.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = await OpenPlacementAsync(_host.SignInAsManager);
        await TypeAsync(cut, "5th", "Ann Five", "225");

        // Act
        await cut.Find(ConfirmButton).ClickAsync();

        // Assert
        cut.Markup.ShouldContain("An unexpected error occurred.");
        cut.Find("input[aria-label='Amount for 5th, Ann Five']").GetAttribute("value").ShouldBe("225");
    }

    [Fact(DisplayName = "Discarding typed amounts should close the confirmation")]
    public async Task Placement_ShouldClose_AfterDiscard()
    {
        // Arrange
        var cut = await OpenPlacementAsync(_host.SignInAsManager);
        await TypeAsync(cut, "5th", "Ann Five", "225");
        await cut.Find(CancelButton).ClickAsync();

        // Act
        await cut.FindAll("button").Single(b => b.TextContent.Trim() == "Discard").ClickAsync();

        // Assert
        cut.FindAll(".payout-list").ShouldBeEmpty();
    }
}