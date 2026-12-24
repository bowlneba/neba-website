using System.Net;

using Bunit;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.ListFineTemplates;
using Neba.Api.Contracts.Fines.ListRegisteredBowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Fines;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.Tournaments.Portal.Fines;

[UnitTest]
[Component("Website.Tournaments.Fines")]
public sealed class FineFormModalTests : IDisposable
{
    private const string TournamentId = "tournament";

    private readonly BunitContext _ctx = new();
    private readonly Mock<IFinesApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly PortalSquad _squad = PortalSquadFactory.Create();
    private FineFormEntry? _saved;

    public FineFormModalTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddLogging();
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _responses.Dispose();
    }

    private void SetupTemplates(params FineTemplateResponse[] templates)
        => _api.Setup(x => x.ListFineTemplatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<FineTemplateResponse> { Items = templates }));

    private void SetupRegistered()
        => _api.Setup(x => x.ListRegisteredBowlersAsync(TournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<RegisteredBowlerResponse>
            {
                Items = [RegisteredBowlerResponseFactory.Create(bowlerId: "bowler", bowlerName: "Abbott, Jo")]
            }));

    private IRenderedComponent<FineFormModal> Render(BowlerFineResponse? fine = null)
        => _ctx.Render<FineFormModal>(parameters => parameters
            .Add(c => c.Fine, fine)
            .Add(c => c.TournamentId, TournamentId)
            .Add(c => c.Squads, [_squad])
            .Add(c => c.OnSaveAsync, entry =>
            {
                _saved = entry;
                return Task.FromResult<ErrorOr<Success>>(Result.Success);
            })
            .Add(c => c.OnClose, () => { })
            .Add(c => c.OnReload, () => { }));

    private static FineTemplateResponse Conduct => FineTemplateResponseFactory.Create(id: "conduct", name: "Conduct", defaultAmount: 10m);

    private static FineTemplateResponse Late => FineTemplateResponseFactory.Create(id: "late", name: "Late", defaultAmount: 5m);

    private static Task ChooseAsync(IRenderedComponent<FineFormModal> cut, string templateId)
        => cut.Find("#fine-template").ChangeAsync(new() { Value = templateId });

    private static string? Amount(IRenderedComponent<FineFormModal> cut)
        => cut.Find("#fine-amount").GetAttribute("value");

    private static Task ChooseBowlerAsync(IRenderedComponent<FineFormModal> cut)
    {
        var list = cut.FindComponent<NebaAutocomplete<string, RegisteredBowlerResponse>>();
        return cut.InvokeAsync(() => list.Instance.ValueChanged.InvokeAsync("bowler"));
    }

    [Fact(DisplayName = "The amount should fill from the fine chosen, and a typed one should stay until another is chosen")]
    public async Task Amount_ShouldFollowTheFineChosen()
    {
        // Arrange
        SetupTemplates(Conduct, Late);
        SetupRegistered();
        var cut = Render();

        // Act
        await ChooseAsync(cut, "conduct");
        var filled = Amount(cut);
        await cut.Find("#fine-amount").InputAsync(new() { Value = "25" });
        await cut.Find("#fine-note").InputAsync(new() { Value = "note" });
        var typed = Amount(cut);
        await ChooseAsync(cut, "late");

        // Assert
        filled.ShouldBe("10.00");
        typed.ShouldBe("25");
        Amount(cut).ShouldBe("5.00");
    }

    [Fact(DisplayName = "A new fine should be sent as entered")]
    public async Task Save_ShouldSendTheFine()
    {
        // Arrange
        SetupTemplates(Conduct);
        SetupRegistered();
        var cut = Render();
        await ChooseBowlerAsync(cut);
        await ChooseAsync(cut, "conduct");
        await cut.Find("#fine-squad").ChangeAsync(new() { Value = _squad.Id });
        await cut.Find("#fine-note").InputAsync(new() { Value = "  Threw a towel.  " });

        // Act
        await cut.Find(".fine-dialog-save").ClickAsync();

        // Assert
        _saved.ShouldNotBeNull();
        _saved.BowlerId.ShouldBe("bowler");
        _saved.BowlerName.ShouldBe("Abbott, Jo");
        _saved.Fine.ShouldBe(new BowlerFineInput
        {
            FineTemplateId = "conduct",
            Amount = 10m,
            SquadId = _squad.Id,
            Note = "Threw a towel."
        });
    }

    [Fact(DisplayName = "The bowler, the fine and the amount should be required")]
    public async Task Save_ShouldRequireFields()
    {
        // Arrange
        SetupTemplates(Conduct);
        SetupRegistered();
        var cut = Render();

        // Act
        await cut.Find(".fine-dialog-save").ClickAsync();

        // Assert
        _saved.ShouldBeNull();
        cut.Find("#fine-bowler-problem").TextContent.ShouldBe("Choose a bowler.");
        cut.Find("#fine-template-problem").TextContent.ShouldBe("Choose a fine.");
        cut.Find("#fine-amount-problem").TextContent.ShouldBe("Enter an amount, like 10.00.");
    }

    [Fact(DisplayName = "A retired fine should not be offered for a new fine")]
    public void Choices_ShouldLeaveOutRetiredFines()
    {
        // Arrange
        SetupTemplates(Conduct, FineTemplateResponseFactory.Create(id: "old", name: "Old", isRetired: true));
        SetupRegistered();

        // Act
        var cut = Render();

        // Assert
        cut.FindAll("#fine-template option").Select(option => option.TextContent)
            .ShouldBe(["Choose a fine", "Conduct"]);
    }

    [Fact(DisplayName = "Changing a fine should keep its retired entry and old name, and not ask for registered bowlers")]
    public void Change_ShouldKeepTheRetiredFine()
    {
        // Arrange
        SetupTemplates(Late, FineTemplateResponseFactory.Create(id: "old", name: "Renamed", isRetired: true));
        var fine = BowlerFineResponseFactory.Create(fineTemplateId: "old", name: "Old name", amount: 15m);

        // Act
        var cut = Render(fine);

        // Assert
        cut.FindAll("#fine-template option").Select(option => option.TextContent)
            .ShouldBe(["Choose a fine", "Late", "Old name"]);
        Amount(cut).ShouldBe("15.00");
        cut.Find(".fine-form-bowler strong").TextContent.ShouldBe(fine.BowlerName);
        _api.Verify(x => x.ListRegisteredBowlersAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Going back to the fine's own entry should bring its own amount back")]
    public async Task Change_ShouldRestoreTheAmount()
    {
        // Arrange
        SetupTemplates(Conduct, Late);
        var cut = Render(BowlerFineResponseFactory.Create(fineTemplateId: "conduct", amount: 15m));

        // Act
        await ChooseAsync(cut, "late");
        var other = Amount(cut);
        await ChooseAsync(cut, "conduct");

        // Assert
        other.ShouldBe("5.00");
        Amount(cut).ShouldBe("15.00");
    }

    [Fact(DisplayName = "A failed load should say so, offer to try again and block saving")]
    public async Task Load_ShouldOfferToTryAgain()
    {
        // Arrange
        _api.SetupSequence(x => x.ListFineTemplatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<CollectionResponse<FineTemplateResponse>>(HttpStatusCode.BadRequest))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<FineTemplateResponse> { Items = [Conduct] }));
        SetupRegistered();
        var cut = Render();
        var alert = cut.Find("[role=alert] p").TextContent;
        var blocked = cut.Find(".fine-dialog-save").HasAttribute("disabled");

        // Act
        await cut.Find("[role=alert] button").ClickAsync();

        // Assert
        alert.ShouldBe("The list of fines could not be loaded.");
        blocked.ShouldBeTrue();
        cut.FindAll("#fine-template option").Count.ShouldBe(2);
    }
}