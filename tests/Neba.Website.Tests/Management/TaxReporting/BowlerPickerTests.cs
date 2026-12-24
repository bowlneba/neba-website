using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers.SearchBowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.Website.Server.Management.TaxReporting;
using Neba.Website.Tests.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class BowlerPickerTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();
    private readonly List<BowlerSearchResponse> _picked = [];

    public void Dispose() => _host.Dispose();

    private void SetupSearch(params BowlerSearchResponse[] found)
        => _host.Bowlers.Setup(x => x.SearchBowlersAsync("Smi", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(new CollectionResponse<BowlerSearchResponse> { Items = found }));

    private IRenderedComponent<BowlerPicker> Render(params string[] excludeIds)
        => _host.Ctx.Render<BowlerPicker>(p => p
            .Add(x => x.Id, "picker")
            .Add(x => x.ExcludeIds, excludeIds)
            .Add(x => x.OnPicked, EventCallback.Factory.Create<BowlerSearchResponse>(this, _picked.Add)));

    private async Task SearchAsync(IRenderedComponent<BowlerPicker> cut, string text)
    {
        await cut.InvokeAsync(() => cut.Find("#picker").TriggerEvent("onfocus", new FocusEventArgs()));
        await cut.InvokeAsync(() => cut.Find("#picker").Input(text));
        _host.Time.Advance(TimeSpan.FromMilliseconds(300));
    }

    [Fact(DisplayName = "Without a label the picker should draw none, so the caller can draw its own")]
    public void Render_ShouldDrawNoLabel_WhenLabelIsNull()
    {
        // Arrange

        // Act
        var cut = Render();

        // Assert
        cut.FindAll("label.sr-only").ShouldBeEmpty();
    }

    [Fact(DisplayName = "The caller's failed check should be marked on the input")]
    public void Render_ShouldPassTheProblemToTheInput()
    {
        // Arrange

        // Act
        var cut = _host.Ctx.Render<BowlerPicker>(p => p
            .Add(x => x.Id, "picker")
            .Add(x => x.Invalid, true)
            .Add(x => x.DescribedBy, "picker-problem")
            .Add(x => x.OnPicked, EventCallback.Factory.Create<BowlerSearchResponse>(this, _picked.Add)));

        // Assert
        cut.Find("#picker").GetAttribute("aria-invalid").ShouldBe("true");
        cut.Find("#picker").GetAttribute("aria-describedby").ShouldBe("picker-problem");
    }

    [Fact(DisplayName = "Fewer than 3 letters should send nothing")]
    public async Task Search_ShouldSendNothing_WhenTooShort()
    {
        // Arrange
        var cut = Render();

        // Act
        await SearchAsync(cut, " Sm ");

        // Assert
        _host.Bowlers.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Choosing a bowler should report that bowler to the caller")]
    public async Task Pick_ShouldReportTheBowler()
    {
        // Arrange
        var bowler = BowlerSearchResponseFactory.Create();
        SetupSearch(bowler);
        var cut = Render();

        // Act
        await SearchAsync(cut, "Smi");
        await cut.WaitForAssertionAsync(() => cut.Find(".neba-autocomplete-option"));
        await cut.Find(".neba-autocomplete-option").ClickAsync();

        // Assert
        _picked.ShouldHaveSingleItem().ShouldBe(bowler);
    }

    [Fact(DisplayName = "An excluded bowler should not be offered")]
    public async Task Search_ShouldLeaveOutExcludedBowlers()
    {
        // Arrange
        var bowler = BowlerSearchResponseFactory.Create();
        SetupSearch(bowler);
        var cut = Render(bowler.BowlerId);

        // Act
        await SearchAsync(cut, "Smi");

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Find(".neba-autocomplete-empty").TextContent.Trim().ShouldBe("No bowler found."));
        cut.FindAll(".neba-autocomplete-option").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed search should say it is unavailable")]
    public async Task Search_ShouldSayUnavailable_WhenItFails()
    {
        // Arrange
        _host.Bowlers.Setup(x => x.SearchBowlersAsync("Smi", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<CollectionResponse<BowlerSearchResponse>>(HttpStatusCode.InternalServerError));
        var cut = Render();

        // Act
        await SearchAsync(cut, "Smi");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".neba-autocomplete-empty").TextContent.Trim()
            .ShouldBe("Search is unavailable right now. Try again in a moment."));
    }
}