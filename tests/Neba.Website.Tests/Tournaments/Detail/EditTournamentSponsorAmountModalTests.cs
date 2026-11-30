using Bunit;

using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Tournaments.EditTournamentSponsorAmount;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail;

namespace Neba.Website.Tests.Tournaments.Detail;

[UnitTest]
[Component("Website.Tournaments.Detail.EditTournamentSponsorAmountModal")]
public sealed class EditTournamentSponsorAmountModalTests : IDisposable
{
    private readonly BunitContext _ctx;

    public EditTournamentSponsorAmountModalTests()
    {
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<EditTournamentSponsorAmountModal> Render(
        TournamentDetailSponsorViewModel sponsor,
        Func<string, EditTournamentSponsorAmountInput, CancellationToken, Task<ErrorOr<Success>>>? onSubmitRequestedAsync = null,
        Action? onSaved = null)
        => _ctx.Render<EditTournamentSponsorAmountModal>(p =>
        {
            p.Add(x => x.IsOpen, true);
            p.Add(x => x.Sponsor, sponsor);
            p.Add(x => x.OnSubmitRequestedAsync, onSubmitRequestedAsync ?? ((_, _, _) => Task.FromResult<ErrorOr<Success>>(Result.Success)));

            if (onSaved is not null)
            {
                p.Add(x => x.OnSaved, onSaved);
            }
        });

    [Fact(DisplayName = "Should prefill the amount input with the sponsor's current amount")]
    public void Render_ShouldPrefillCurrentAmount()
    {
        // Arrange
        var sponsor = TournamentDetailSponsorViewModelFactory.Create(sponsorshipAmount: 750m);

        // Act
        var cut = Render(sponsor);

        // Assert
        cut.Find("#sponsor-edit-amount").GetAttribute("value").ShouldBe("750");
    }

    [Fact(DisplayName = "Should submit the sponsor id and new amount and raise OnSaved on success")]
    public void Submit_ShouldCallDelegateAndRaiseSaved_WhenSuccessful()
    {
        // Arrange
        var sponsor = TournamentDetailSponsorViewModelFactory.Create(sponsorId: "01000000000000000000000001", sponsorshipAmount: 500m);
        string? submittedId = null;
        decimal? submittedAmount = null;
        var saved = false;
        var cut = Render(
            sponsor,
            (id, input, _) =>
            {
                submittedId = id;
                submittedAmount = input.SponsorshipAmount;
                return Task.FromResult<ErrorOr<Success>>(Result.Success);
            },
            onSaved: () => saved = true);

        // Act
        cut.Find("#sponsor-edit-amount").Input("900.50");
        cut.Find("button.neba-btn-primary").Click();

        // Assert
        submittedId.ShouldBe("01000000000000000000000001");
        submittedAmount.ShouldBe(900.50m);
        saved.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should show the error and not raise OnSaved when the update fails")]
    public void Submit_ShouldShowError_WhenUpdateFails()
    {
        // Arrange
        var sponsor = TournamentDetailSponsorViewModelFactory.Create();
        var saved = false;
        var cut = Render(
            sponsor,
            (_, _, _) => Task.FromResult<ErrorOr<Success>>(Error.Conflict("Tournament.SponsorNotAttached", "The specified sponsor is not attached to this tournament.")),
            onSaved: () => saved = true);

        // Act
        cut.Find("#sponsor-edit-amount").Input("123");
        cut.Find("button.neba-btn-primary").Click();

        // Assert
        cut.Markup.ShouldContain("The specified sponsor is not attached to this tournament.");
        saved.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should disable Save when the amount is unchanged")]
    public void Save_ShouldBeDisabled_WhenAmountUnchanged()
    {
        // Arrange
        var sponsor = TournamentDetailSponsorViewModelFactory.Create(sponsorshipAmount: 750m);

        // Act
        var cut = Render(sponsor);

        // Assert
        cut.Find("button.neba-btn-primary").HasAttribute("disabled").ShouldBeTrue();
    }

    [Theory(DisplayName = "Should disable Save when the amount is empty or above the maximum")]
    [InlineData("", TestDisplayName = "empty")]
    [InlineData("100000", TestDisplayName = "above the maximum")]
    public void Save_ShouldBeDisabled_WhenAmountInvalid(string value)
    {
        // Arrange
        var sponsor = TournamentDetailSponsorViewModelFactory.Create(sponsorshipAmount: 750m);
        var cut = Render(sponsor);

        // Act
        cut.Find("#sponsor-edit-amount").Input(value);

        // Assert
        cut.Find("button.neba-btn-primary").HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "Should limit the amount input to the maximum")]
    public void Render_ShouldSetMaxOnAmountInput()
    {
        // Arrange
        var sponsor = TournamentDetailSponsorViewModelFactory.Create();

        // Act
        var cut = Render(sponsor);

        // Assert
        cut.Find("#sponsor-edit-amount").GetAttribute("max").ShouldBe("99999.99");
    }

#pragma warning disable VSTHRD003 // The test starts both tasks and holds the save open on purpose.
    [Fact(DisplayName = "Should stay open when closed during a save")]
    public async Task Close_ShouldBeIgnored_WhileSaving()
    {
        // Arrange
        var save = new TaskCompletionSource<ErrorOr<Success>>();
        var closed = false;
        var cut = _ctx.Render<EditTournamentSponsorAmountModal>(p =>
        {
            p.Add(x => x.IsOpen, true);
            p.Add(x => x.Sponsor, TournamentDetailSponsorViewModelFactory.Create(sponsorshipAmount: 500m));
            p.Add(x => x.OnSubmitRequestedAsync, (_, _, _) => save.Task);
            p.Add(x => x.OnClose, () => closed = true);
        });
        await cut.Find("#sponsor-edit-amount").InputAsync("900");
        var submit = cut.Find("button.neba-btn-primary").ClickAsync();

        // Act
        await cut.Find("button.neba-modal-close").ClickAsync();

        // Assert
        closed.ShouldBeFalse();
        cut.Markup.ShouldNotContain("Discard unsaved changes?");
        save.SetResult(Result.Success);
        await submit;
    }
#pragma warning restore VSTHRD003

    [Fact(DisplayName = "Cancel should close at once when unchanged, and ask before discarding a typed amount")]
    public async Task Cancel_ShouldCloseOrConfirm()
    {
        // Arrange
        var closes = 0;
        var cut = _ctx.Render<EditTournamentSponsorAmountModal>(p =>
        {
            p.Add(x => x.IsOpen, true);
            p.Add(x => x.Sponsor, TournamentDetailSponsorViewModelFactory.Create(sponsorshipAmount: 500m));
            p.Add(x => x.OnClose, () => closes++);
        });
        await cut.Find("button.neba-modal-close").ClickAsync();
        var closedAtOnce = closes;
        await cut.Find("#sponsor-edit-amount").InputAsync("900");
        await cut.Find("button.neba-modal-close").ClickAsync();
        var closedBeforeConfirm = closes;

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        closedAtOnce.ShouldBe(1);
        closedBeforeConfirm.ShouldBe(1);
        closes.ShouldBe(2);
    }
}