using Bunit;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Components;
using Neba.Website.Server.Fines;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class MarkFinePaidModalTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private int _closed;
    private int _reloaded;

    public MarkFinePaidModalTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddLogging();
    }

    public void Dispose() => _ctx.Dispose();

    private static readonly DateOnly StartingDate = new(2027, 1, 10);
    private static readonly PortalSquad Squad = PortalSquadFactory.Create(startsAt: new DateTime(2027, 1, 9, 9, 0, 0, DateTimeKind.Unspecified));
    private FinePaymentEntry? _saved;

    private IRenderedComponent<MarkFinePaidModal> Render(IReadOnlyList<PortalSquad>? squads = null)
        => _ctx.Render<MarkFinePaidModal>(parameters => parameters
            .Add(c => c.Fine, BowlerFineResponseFactory.Create())
            .Add(c => c.Squads, squads)
            .Add(c => c.StartingDate, StartingDate)
            .Add(c => c.OnSaveAsync, entry =>
            {
                _saved = entry;
                return Task.FromResult<ErrorOr<Success>>(Result.Success);
            })
            .Add(c => c.OnClose, () => _closed++)
            .Add(c => c.OnReload, () => _reloaded++));

    private static DateOnly? DatePaid(IRenderedComponent<MarkFinePaidModal> cut)
        => cut.FindComponent<NebaDateInput>().Instance.Value;

    private static Task SaveAsync(IRenderedComponent<MarkFinePaidModal> cut)
        => cut.Find(".fine-dialog-save").ClickAsync();

    [Fact(DisplayName = "A payment between tournaments should start on the date given, with no squad")]
    public async Task Save_ShouldSendTheStartingDate_WithNoSquads()
    {
        // Arrange
        var cut = Render();

        // Act
        await SaveAsync(cut);

        // Assert
        cut.FindAll("input[type=radio]").ShouldBeEmpty();
        _saved.ShouldBe(new FinePaymentEntry(StartingDate, null));
    }

    [Fact(DisplayName = "Choosing a squad should fill its date and send it")]
    public async Task Choose_ShouldUseTheSquadDate()
    {
        // Arrange
        var cut = Render([Squad]);
        var before = DatePaid(cut);

        // Act
        await cut.FindAll("input[type=radio]")[0].ChangeAsync(new() { Value = Squad.Id });
        await SaveAsync(cut);

        // Assert
        before.ShouldBeNull();
        _saved.ShouldBe(new FinePaymentEntry(new DateOnly(2027, 1, 9), Squad.Id));
    }

    [Fact(DisplayName = "A squad dated after the starting date should not be offered")]
    public void Render_ShouldDisableASquad_WhenItIsStillAhead()
    {
        // Arrange
        var ahead = PortalSquadFactory.Create(startsAt: new DateTime(2027, 1, 11, 9, 0, 0, DateTimeKind.Unspecified));

        // Act
        var cut = Render([Squad, ahead]);

        // Assert
        cut.FindAll("input[type=radio]").Select(radio => radio.HasAttribute("disabled")).ShouldBe([false, true, false]);
        cut.FindAll(".paid-choice")[1].TextContent.ShouldContain("(not yet bowled)");
    }

    [Fact(DisplayName = "Choosing Finals should fill the starting date and send no squad")]
    public async Task Choose_ShouldUseTheStartingDate_ForFinals()
    {
        // Arrange
        var cut = Render([Squad]);

        // Act
        await cut.FindAll("input[type=radio]")[1].ChangeAsync(new() { Value = "finals" });
        await SaveAsync(cut);

        // Assert
        _saved.ShouldBe(new FinePaymentEntry(StartingDate, null));
    }

    [Fact(DisplayName = "A squad or Finals should be required")]
    public async Task Save_ShouldRequireAChoice()
    {
        // Arrange
        var cut = Render([Squad]);

        // Act
        await SaveAsync(cut);

        // Assert
        _saved.ShouldBeNull();
        cut.Find("#fine-paid-squad-problem").TextContent.ShouldBe("Choose a squad or Finals.");
        cut.Find("#fine-paid-on-problem").TextContent.ShouldBe("Enter the date paid.");
    }
}