using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.ListOilPatterns;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Services;

using Refit.Testing;

using OilPatternListPage = Neba.Website.Server.Management.Seasons.OilPatterns.OilPatternList;

namespace Neba.Website.Tests.Management.OilPatterns;

[UnitTest]
[Component("Website.Management.OilPatterns")]
public sealed class OilPatternListTests : IDisposable
{
    private const string Route = "/management/oil-patterns";

    private readonly BunitContext _ctx = new();
    private readonly Mock<IOilPatternsApi> _api = new(MockBehavior.Strict);
    private readonly BunitAuthorizationContext _authorization;

    public OilPatternListTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authorization = _ctx.AddAuthorization();
        _authorization.SetAuthorized("staff@example.com");

        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddSingleton<HelpDocumentService>();

        Navigate(Route);
    }

    public void Dispose() => _ctx.Dispose();

    private BunitNavigationManager Navigation => (BunitNavigationManager)_ctx.Services.GetRequiredService<NavigationManager>();

    private void Navigate(string address) => Navigation.NavigateTo(address);

    private void SetupPatterns(IReadOnlyCollection<OilPatternSummaryResponse> patterns, bool fails = false)
    {
        using var response = new StubApiResponse<CollectionResponse<OilPatternSummaryResponse>>
        {
            IsSuccessStatusCode = !fails,
            StatusCode = fails ? HttpStatusCode.NotFound : HttpStatusCode.OK,
            Content = fails ? null : new CollectionResponse<OilPatternSummaryResponse> { Items = patterns }
        };

        _api.Setup(x => x.ListOilPatternsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);
    }

    private static OilPatternSummaryResponse[] Numbered(int count)
        => [.. Enumerable.Range(1, count).Select(number => OilPatternSummaryResponseFactory.Create(
            oilPatternId: "id" + number, name: $"Pattern {number:00}", length: 30 + (number % 20)))];

    private IRenderedComponent<OilPatternListPage> Render(int debounceMilliseconds = 0)
        => _ctx.Render<OilPatternListPage>(p => p.Add(c => c.SearchDebounceMilliseconds, debounceMilliseconds));

    private static IEnumerable<string> Names(IRenderedComponent<OilPatternListPage> cut)
        => cut.FindAll("tbody tr td:first-child a").Select(link => link.TextContent);

    [Fact(DisplayName = "The patterns should load once, however the address changes")]
    public async Task Render_ShouldLoadOnce()
    {
        // Arrange
        SetupPatterns(Numbered(3));
        var cut = Render();

        // Act
        Navigate(Route + "?sort=length");
        Navigate(Route + "?search=01");

        // Assert
        await cut.WaitForAssertionAsync(() => Names(cut).ShouldBe(["Pattern 01"]));
        _api.Verify(x => x.ListOilPatternsAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "The address should filter and sort what is shown")]
    public void Render_ShouldFollowAddress()
    {
        // Arrange
        SetupPatterns(Numbered(5));
        Navigate(Route + "?minLength=32&maxLength=34&sort=length&desc=true&search=pat");

        // Act
        var cut = Render();

        // Assert
        Names(cut).ShouldBe(["Pattern 04", "Pattern 03", "Pattern 02"]);
        cut.Find("input[type=search]").GetAttribute("value").ShouldBe("pat");
        cut.FindAll("th[aria-sort=descending]").ShouldHaveSingleItem().TextContent.Trim().ShouldBe("Distance");
    }

    [Fact(DisplayName = "A filter or sort change should return to page one and replace the history entry")]
    public async Task Sort_ShouldReturnToFirstPage_AndReplaceHistory()
    {
        // Arrange
        SetupPatterns(Numbered(30));
        Navigate(Route + "?page=2");
        var cut = Render();

        // Act
        await cut.FindAll("th button").First(button => button.TextContent == "Distance").ClickAsync();

        // Assert
        Navigation.Uri.ShouldEndWith(Route + "?sort=length");
        Navigation.History.First().Options.ReplaceHistoryEntry.ShouldBeTrue();
    }

    [Fact(DisplayName = "Typing should search once, after the pause")]
    public async Task Search_ShouldNavigateOnce_AfterThePause()
    {
        // Arrange
        SetupPatterns(Numbered(3));
        var cut = Render(debounceMilliseconds: 100);
        var moves = 0;
        Navigation.LocationChanged += (_, _) => moves++;
        var search = cut.Find("input[type=search]");

        // Act
        var first = search.InputAsync("Pattern 0");
        var second = search.InputAsync("Pattern 02");
        await Task.WhenAll(first, second);

        // Assert
        await cut.WaitForAssertionAsync(() => Names(cut).ShouldBe(["Pattern 02"]));
        moves.ShouldBe(1);
    }

    [Fact(DisplayName = "A page past the end should show the last page")]
    public void Render_ShouldShowLastPage_WhenPageIsPastTheEnd()
    {
        // Arrange
        SetupPatterns(Numbered(30));
        Navigate(Route + "?page=9");

        // Act
        var cut = Render();

        // Assert
        Names(cut).Count().ShouldBe(5);
        cut.Find(".range-text").TextContent.ShouldBe("26–30 of 30");
    }

    [Theory(DisplayName = "Failed and empty lists should say so")]
    [InlineData(true, "Oil patterns could not be loaded", TestDisplayName = "Failed")]
    [InlineData(false, "No patterns yet", TestDisplayName = "Empty")]
    public void Render_ShouldSayWhyNothingShows(bool fails, string heading)
    {
        // Arrange
        SetupPatterns([], fails);

        // Act
        var cut = Render();

        // Assert
        cut.Find(".empty h2").TextContent.ShouldBe(heading);
    }

    [Theory(DisplayName = "Add pattern should show only with Create")]
    [InlineData(true, TestDisplayName = "With it")]
    [InlineData(false, TestDisplayName = "Without it")]
    public void Render_ShouldOfferAdd_OnlyWithCreate(bool hasPermission)
    {
        // Arrange
        _authorization.SetPolicies(hasPermission ? [Permissions.CreateOilPatterns.PolicyName] : []);
        SetupPatterns([]);

        // Act
        var cut = Render();

        // Assert
        cut.FindAll("a[href='/management/oil-patterns/new']").Count.ShouldBe(hasPermission ? 1 : 0);
    }

    [Fact(DisplayName = "A pattern with no Kegel ID should have a blank Kegel cell")]
    public void Render_ShouldLeaveKegelCellBlank_WhenThereIsNoId()
    {
        // Arrange
        var kegelId = Guid.NewGuid();
        SetupPatterns(
        [
            OilPatternSummaryResponseFactory.Create(oilPatternId: "1", name: "Listed", kegelId: kegelId),
            OilPatternSummaryResponseFactory.Create(oilPatternId: "2", name: "Unlisted")
        ]);

        // Act
        var cut = Render();

        // Assert
        var cells = cut.FindAll("tbody tr td:last-child");
        cells[0].QuerySelector("a")!.GetAttribute("href").ShouldBe("https://patternlibrary.kegel.net/pattern/" + kegelId);
        cells[1].TextContent.Trim().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Filters that match nothing should say so and show no pager")]
    public void Render_ShouldSayNothingMatches_WhenFiltersExcludeEveryPattern()
    {
        // Arrange
        SetupPatterns(Numbered(3));
        Navigate(Route + "?search=zzz");

        // Act
        var cut = Render();

        // Assert
        cut.Find(".empty h2").TextContent.ShouldBe("No patterns match");
        cut.FindAll(".pager").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Each slider should filter its own values")]
    [InlineData("Distance", "?minLength=3&maxLength=4", TestDisplayName = "Distance")]
    [InlineData("Ratio", "?minRatio=3&maxRatio=4", TestDisplayName = "Ratio")]
    [InlineData("Volume", "?minVolume=3&maxVolume=4", TestDisplayName = "Volume")]
    public async Task Slider_ShouldFilterItsOwnValues(string label, string query)
    {
        // Arrange
        SetupPatterns(Numbered(3));
        var cut = Render();
        var slider = cut.FindComponents<RangeSlider>().Single(c => c.Instance.Label == label);

        // Act
        await cut.InvokeAsync(() => slider.Instance.NotifyRangeChanged(3, 4));

        // Assert
        Navigation.Uri.ShouldEndWith(Route + query);
    }

    [Fact(DisplayName = "Clear filters should show every pattern again")]
    public async Task Clear_ShouldShowEveryPattern()
    {
        // Arrange
        SetupPatterns(Numbered(3));
        Navigate(Route + "?search=01");
        var cut = Render();

        // Act
        await cut.FindAll("button").Single(button => button.TextContent.Trim() == "Clear filters").ClickAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => Names(cut).Count().ShouldBe(3));
        Navigation.Uri.ShouldEndWith(Route);
    }

    [Fact(DisplayName = "A failed list should load on another try")]
    public async Task TryAgain_ShouldLoadTheList()
    {
        // Arrange
        SetupPatterns([], fails: true);
        var cut = Render();
        SetupPatterns(Numbered(2));

        // Act
        await cut.FindAll("button").Single(button => button.TextContent.Trim() == "Try again").ClickAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => Names(cut).Count().ShouldBe(2));
    }
}