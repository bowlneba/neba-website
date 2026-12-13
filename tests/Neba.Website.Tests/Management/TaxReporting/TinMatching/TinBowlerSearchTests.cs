using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers.SearchBowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.TinMatching;
using Neba.Website.Tests.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.TinMatching;

[UnitTest]
[Component("Website.Management.TinMatching")]
public sealed class TinBowlerSearchTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    private void SetupSearch(params BowlerSearchResponse[] found)
        => _host.Bowlers.Setup(x => x.SearchBowlersAsync("Smi", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(new CollectionResponse<BowlerSearchResponse> { Items = found }));

    private static Task TypeAsync(IRenderedComponent<TinBowlerSearch> cut, string text)
        => cut.InvokeAsync(() => cut.Find("#tin-search").Input(text));

    private static Task FocusAsync(IRenderedComponent<TinBowlerSearch> cut)
        => cut.InvokeAsync(() => cut.Find("#tin-search").TriggerEvent("onfocus", new FocusEventArgs()));

    [Fact(DisplayName = "Fewer than 3 letters should send nothing")]
    public async Task Search_ShouldSendNothing_WhenTooShort()
    {
        // Arrange
        var cut = _host.Ctx.Render<TinBowlerSearch>();
        await FocusAsync(cut);

        // Act
        await TypeAsync(cut, "Sm");
        _host.Time.Advance(TimeSpan.FromSeconds(1));

        // Assert
        _host.Bowlers.Invocations.ShouldBeEmpty();
        cut.Find(".neba-autocomplete-empty").TextContent.Trim().ShouldBe("Type at least 3 letters to search.");
    }

    [Fact(DisplayName = "A search should be sent once, after 300 ms, and choosing a bowler should open the record")]
    public async Task Search_ShouldSendOnce_ThenOpenTheRecord()
    {
        // Arrange
        var bowler = BowlerSearchResponseFactory.Create();
        SetupSearch(bowler);
        var cut = _host.Ctx.Render<TinBowlerSearch>();
        await FocusAsync(cut);

        // Act
        await TypeAsync(cut, "Smi");
        var sentEarly = _host.Bowlers.Invocations.Count;
        _host.Time.Advance(TimeSpan.FromMilliseconds(300));
        await cut.WaitForAssertionAsync(() => cut.Find(".neba-autocomplete-option"));
        await cut.Find(".neba-autocomplete-option").ClickAsync();

        // Assert
        sentEarly.ShouldBe(0);
        _host.Bowlers.Invocations.Count.ShouldBe(1);
        _host.Navigation.Uri.ShouldEndWith(TaxEarningsModule.TaxRecordHref(bowler.BowlerId));
    }

    [Fact(DisplayName = "Typing again within 300 ms should send only the later search")]
    public async Task Search_ShouldSendOnlyTheLatest_WhenTypedAgain()
    {
        // Arrange
        _host.Bowlers.Setup(x => x.SearchBowlersAsync("Smit", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(new CollectionResponse<BowlerSearchResponse> { Items = [] }));
        var cut = _host.Ctx.Render<TinBowlerSearch>();
        await FocusAsync(cut);
        await TypeAsync(cut, "Smi");
        _host.Time.Advance(TimeSpan.FromMilliseconds(200));

        // Act
        await TypeAsync(cut, "Smit");

        // The later search's wait starts once the earlier one is cancelled, so time moves until it is sent.
        for (var attempt = 0; attempt < 100 && _host.Bowlers.Invocations.Count == 0; attempt++)
        {
            _host.Time.Advance(TimeSpan.FromMilliseconds(300));
            await Task.Delay(10, Xunit.TestContext.Current.CancellationToken);
        }

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Find(".neba-autocomplete-empty").TextContent.Trim().ShouldBe("No bowler found."));
        _host.Bowlers.Invocations.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A search not yet answered should say it is searching")]
    public async Task Search_ShouldSaySearching_WhileWaiting()
    {
        // Arrange
        var cut = _host.Ctx.Render<TinBowlerSearch>();
        await FocusAsync(cut);

        // Act
        await TypeAsync(cut, "Smi");

        // Assert
        cut.Find(".neba-autocomplete-empty").TextContent.Trim().ShouldBe("Searching...");
    }

    [Fact(DisplayName = "A failed search should say it is unavailable")]
    public async Task Search_ShouldSayUnavailable_WhenItFails()
    {
        // Arrange
        _host.Bowlers.Setup(x => x.SearchBowlersAsync("Smi", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<CollectionResponse<BowlerSearchResponse>>(HttpStatusCode.InternalServerError));
        var cut = _host.Ctx.Render<TinBowlerSearch>();
        await FocusAsync(cut);

        // Act
        await TypeAsync(cut, "Smi");
        _host.Time.Advance(TimeSpan.FromMilliseconds(300));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".neba-autocomplete-empty").TextContent.Trim()
            .ShouldBe("Search is unavailable right now. Try again in a moment."));
    }
}