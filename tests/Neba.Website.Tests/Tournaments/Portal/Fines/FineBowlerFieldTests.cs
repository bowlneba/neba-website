using Bunit;
using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Fines.ListRegisteredBowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Fines;
using Neba.Website.Server.Components;
using Neba.Website.Server.Management.TaxReporting;
using Neba.Website.Server.Tournaments.Portal.Fines;
using Neba.Website.Tests.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Tournaments.Portal.Fines;

[UnitTest]
[Component("Website.Tournaments.Fines")]
public sealed class FineBowlerFieldTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();
    private readonly List<FineBowler?> _changes = [];
    private readonly RegisteredBowlerResponse _registered = RegisteredBowlerResponseFactory.Create(bowlerId: "one", bowlerName: "Abbott, Jo");

    public void Dispose() => _host.Dispose();

    private IRenderedComponent<FineBowlerField> Render(FineBowler? value = null)
        => _host.Ctx.Render<FineBowlerField>(p => p
            .Add(c => c.Registered, [_registered])
            .Add(c => c.Value, value)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<FineBowler?>(this, _changes.Add)));

    private static Task SwitchAsync(IRenderedComponent<FineBowlerField> cut)
        => cut.Find(".fine-bowler-switch").ClickAsync();

    [Fact(DisplayName = "Choosing a registered bowler should report that bowler")]
    public async Task Pick_ShouldReportARegisteredBowler()
    {
        // Arrange
        var cut = Render();
        var list = cut.FindComponent<NebaAutocomplete<string, RegisteredBowlerResponse>>();

        // Act
        await cut.InvokeAsync(() => list.Instance.ValueChanged.InvokeAsync("one"));

        // Assert
        _changes.ShouldHaveSingleItem().ShouldBe(new FineBowler("one", "Abbott, Jo"));
    }

    [Fact(DisplayName = "The switch should search all bowlers, and then go back")]
    public async Task Switch_ShouldChangeWhichBowlersAreSearched()
    {
        // Arrange
        var cut = Render();

        // Act
        await SwitchAsync(cut);
        var searchedAll = cut.FindComponents<BowlerPicker>().Count;
        var text = cut.Find(".fine-bowler-switch").TextContent.Trim();
        await SwitchAsync(cut);

        // Assert
        searchedAll.ShouldBe(1);
        text.ShouldBe("Show only bowlers registered here");
        cut.FindComponents<BowlerPicker>().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A bowler found among all bowlers should be reported")]
    public async Task Pick_ShouldReportAnyBowler()
    {
        // Arrange
        var bowler = BowlerSearchResponseFactory.Create();
        var cut = Render();
        await SwitchAsync(cut);
        var picker = cut.FindComponent<BowlerPicker>();

        // Act
        await cut.InvokeAsync(() => picker.Instance.OnPicked.InvokeAsync(bowler));

        // Assert
        _changes.ShouldHaveSingleItem().ShouldBe(new FineBowler(bowler.BowlerId, bowler.Name));
    }

    [Fact(DisplayName = "A chosen bowler should be named, with a way to choose another")]
    public async Task ChooseAnother_ShouldClearTheBowler()
    {
        // Arrange
        var cut = Render(new FineBowler("one", "Abbott, Jo"));
        var shown = cut.Find(".fine-bowler-picked").TextContent;

        // Act
        await cut.Find(".fine-bowler-picked button").ClickAsync();

        // Assert
        shown.ShouldContain("Abbott, Jo");
        _changes.ShouldHaveSingleItem().ShouldBeNull();
    }
}
