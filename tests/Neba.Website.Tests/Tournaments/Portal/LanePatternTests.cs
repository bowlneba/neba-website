using System.Globalization;
using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.CreateOilPattern;
using Neba.Api.Contracts.OilPatterns.ListOilPatterns;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Contracts.Tournaments.SetTournamentOilPattern;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;
using Neba.Website.Server.Tournaments.Portal;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.LanePattern")]
public sealed class LanePatternTests : IDisposable
{
    private static readonly DateTimeOffset FutureReveal = new(2099, 1, 15, 23, 0, 0, TimeSpan.Zero);
    private static readonly DateTime FutureRevealLocal = new(2099, 1, 15, 18, 0, 0, DateTimeKind.Unspecified);

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _tournamentsApi = new(MockBehavior.Strict);
    private readonly Mock<IOilPatternsApi> _oilPatternsApi = new(MockBehavior.Strict);
    private readonly Mock<IClientTimeZoneService> _timeZone = new(MockBehavior.Strict);
    private readonly ToastService _toastService = new();
    private readonly BunitAuthorizationContext _authorization;

    public LanePatternTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authorization = _ctx.AddAuthorization();
        _authorization.SetAuthorized("staff@example.com");
        _authorization.SetPolicies(Permissions.CreateOilPatterns.PolicyName);
        _ctx.Services.AddSingleton(_tournamentsApi.Object);
        _ctx.Services.AddSingleton(_oilPatternsApi.Object);
        _ctx.Services.AddSingleton(_timeZone.Object);
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        SetupPatterns(OilPatternSummaryResponseFactory.Create());
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    [Fact(DisplayName = "With no pattern, the page says which categories bowlers see and offers no removal")]
    public void Render_ShouldShowCategoriesAndNoRemove_WhenNoPatternIsSet()
    {
        // Arrange
        SetupTournament(TournamentDetailResponseFactory.Create(patternLengthCategory: "Medium", patternRatioCategory: "Sport"));

        // Act
        var cut = Render();

        // Assert
        cut.Find(".pattern.empty").TextContent.ShouldContain("Bowlers see Medium and Sport only.");
        cut.FindAll(".lane-pattern-remove").ShouldBeEmpty();
    }

    [Fact(DisplayName = "With no pattern and no categories, the page says bowlers see no lane condition")]
    public void Render_ShouldSayNoCondition_WhenThereAreNoCategories()
    {
        // Arrange
        SetupTournament(TournamentDetailResponseFactory.Create());

        // Act
        var cut = Render();

        // Assert
        cut.Find(".pattern.empty").TextContent.ShouldContain("Bowlers see no lane condition.");
    }

    [Fact(DisplayName = "A pattern whose reveal is ahead is shown as hidden, with the local time")]
    public void Render_ShouldSayHidden_WhenRevealIsInTheFuture()
    {
        // Arrange
        SetupTournament(WithPattern(FutureReveal));
        SetupToLocal();

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Hidden from bowlers");
        cut.Markup.ShouldContain("January 15, 2099, 6:00 PM");
        cut.FindAll(".lane-pattern-remove").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A pattern with no reveal time is shown as visible to bowlers")]
    public void Render_ShouldSayVisible_WhenThereIsNoRevealTime()
    {
        // Arrange
        SetupTournament(WithPattern(reveal: null));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Bowlers can see it.");
    }

    [Fact(DisplayName = "Saving with no pattern chosen asks for one and calls nothing")]
    public void Save_ShouldAskForPattern_WhenNoneIsChosen()
    {
        // Arrange
        SetupTournament(TournamentDetailResponseFactory.Create());
        var cut = Render();

        // Act
        cut.Find(".lane-pattern-save").Click();

        // Assert
        cut.Markup.ShouldContain("Choose a pattern first.");
    }

    [Fact(DisplayName = "Saving sends the chosen pattern and the reveal time in UTC, and clears the dirty flag")]
    public async Task Save_ShouldSendPatternAndUtcTime()
    {
        // Arrange
        SetupTournament(WithPattern(FutureReveal));
        SetupToLocal();
        var entered = new DateTime(2099, 2, 1, 17, 0, 0, DateTimeKind.Unspecified);
        var utc = new DateTimeOffset(2099, 2, 1, 22, 0, 0, TimeSpan.Zero);
        _timeZone.Setup(s => s.ToUtcAsync(entered)).ReturnsAsync(utc);
        SetTournamentOilPatternRequest? sent = null;
        using var response = Success();
        _tournamentsApi
            .Setup(x => x.SetTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<SetTournamentOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, SetTournamentOilPatternRequest, CancellationToken>((_, request, _) => sent = request)
            .ReturnsAsync(response);
        var cut = Render();
        await EnterRevealAsync(cut, entered);
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();

        // Act
        await cut.Find(".lane-pattern-save").ClickAsync();

        // Assert
        sent.ShouldNotBeNull();
        sent.Pattern.OilPatternId.ShouldBe(TournamentDetailOilPatternResponseFactory.ValidOilPatternId);
        sent.Pattern.RevealDateTime.ShouldBe(utc);
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();
    }

    [Fact(DisplayName = "A refused save shows the reason and keeps the page dirty")]
    public async Task Save_ShouldShowError_WhenApiRefuses()
    {
        // Arrange
        SetupTournament(WithPattern(reveal: null));
        var entered = new DateTime(2099, 2, 1, 17, 0, 0, DateTimeKind.Unspecified);
        _timeZone.Setup(s => s.ToUtcAsync(entered)).ReturnsAsync(FutureReveal);
        using var response = Failure();
        _tournamentsApi
            .Setup(x => x.SetTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<SetTournamentOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var cut = Render();
        await EnterRevealAsync(cut, entered);

        // Act
        await cut.Find(".lane-pattern-save").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("Not Saved");
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
    }

    [Fact(DisplayName = "Remove asks first, and removes only when confirmed")]
    public void Remove_ShouldAskFirst()
    {
        // Arrange
        SetupTournament(WithPattern(reveal: null));
        using var response = Success();
        _tournamentsApi
            .Setup(x => x.RemoveTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var cut = Render();

        // Act
        cut.Find(".lane-pattern-remove").Click();
        _tournamentsApi.Verify(x => x.RemoveTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        cut.Find(".confirm-action-modal-confirm").Click();

        // Assert
        _tournamentsApi.Verify(x => x.RemoveTournamentOilPatternAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A tournament that cannot be loaded shows an error and no form")]
    public void Render_ShouldShowError_WhenTournamentCannotBeLoaded()
    {
        // Arrange
        using var response = new StubApiResponse<TournamentDetailResponse> { IsSuccessStatusCode = false, StatusCode = HttpStatusCode.NotFound };
        _tournamentsApi
            .Setup(x => x.GetTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Unable to Load");
        cut.FindAll(".lane-pattern-save").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A second click while the time zone is being read saves once")]
    public async Task Save_ShouldSendOnce_WhenClickedTwice()
    {
        // Arrange
        SetupTournament(WithPattern(reveal: null));
        var conversion = new TaskCompletionSource<DateTimeOffset>();
        _timeZone.Setup(x => x.ToUtcAsync(FutureRevealLocal)).Returns(conversion.Task);
        var saves = 0;
        using var response = Success();
        _tournamentsApi
            .Setup(x => x.SetTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<SetTournamentOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .Callback(() => saves++)
            .ReturnsAsync(response);
        var cut = Render();
        await EnterRevealAsync(cut, FutureRevealLocal);

        // Act
        var first = cut.Find(".lane-pattern-save").ClickAsync();
        var second = cut.Find(".lane-pattern-save").ClickAsync();
        conversion.SetResult(FutureReveal);
        await Task.WhenAll(first, second);

        // Assert
        saves.ShouldBe(1);
    }

    [Fact(DisplayName = "A new tournament ID on the same page loads that tournament")]
    public void Render_ShouldLoadAgain_WhenTournamentIdChanges()
    {
        // Arrange
        const string other = "01JX0000000000000000000999";
        SetupTournament(TournamentDetailResponseFactory.Create());
        using var response = new StubApiResponse<TournamentDetailResponse>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = TournamentDetailResponseFactory.Create(patternLengthCategory: "Long")
        };
        _tournamentsApi.Setup(x => x.GetTournamentAsync(other, It.IsAny<CancellationToken>())).ReturnsAsync(response);
        var cut = Render();

        // Act
        cut.Render(parameters => parameters.Add(page => page.Id, other));

        // Assert
        cut.WaitForAssertion(() => cut.Find(".pattern.empty").TextContent.ShouldContain("Bowlers see Long only."));
    }

    private IRenderedComponent<LanePattern> Render()
        => _ctx.Render<LanePattern>(parameters => parameters.Add(page => page.Id, TournamentDetailResponseFactory.ValidId));

    private static TournamentDetailResponse WithPattern(DateTimeOffset? reveal)
        => TournamentDetailResponseFactory.Create(
            oilPatternRevealDateTime: reveal,
            oilPatterns: [TournamentDetailOilPatternResponseFactory.Create()]);

    private void SetupToLocal()
        => _timeZone
            .Setup(s => s.ToLocalAsync(FutureReveal))
            .ReturnsAsync(new DateTimeOffset(FutureRevealLocal, TimeSpan.FromHours(-5)));

    private static Task EnterRevealAsync(IRenderedComponent<LanePattern> cut, DateTime value)
    {
        var input = cut.FindComponent<NebaDateTimeInput>();
        var hour12 = value.Hour % 12 == 0 ? 12 : value.Hour % 12;

        return cut.InvokeAsync(() => input.Instance.NotifySegmentsChanged(
            value.Month.ToString("D2", CultureInfo.InvariantCulture),
            value.Day.ToString("D2", CultureInfo.InvariantCulture),
            value.Year.ToString("D4", CultureInfo.InvariantCulture),
            hour12.ToString("D2", CultureInfo.InvariantCulture),
            value.Minute.ToString("D2", CultureInfo.InvariantCulture),
            value.Hour < 12 ? "AM" : "PM"));
    }

    private static StubApiResponse<object> Success()
        => new() { IsSuccessStatusCode = true, StatusCode = HttpStatusCode.NoContent };

    private static StubApiResponse<object> Failure()
        => new() { IsSuccessStatusCode = false, StatusCode = HttpStatusCode.Conflict };

    private void SetupTournament(TournamentDetailResponse tournament)
    {
        using var response = new StubApiResponse<TournamentDetailResponse>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = tournament
        };

        _tournamentsApi
            .Setup(x => x.GetTournamentAsync(TournamentDetailResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupPatterns(params OilPatternSummaryResponse[] patterns)
    {
        using var response = new StubApiResponse<CollectionResponse<OilPatternSummaryResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = new CollectionResponse<OilPatternSummaryResponse> { Items = patterns }
        };

        _oilPatternsApi
            .Setup(x => x.ListOilPatternsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    [Fact(DisplayName = "An unfinished reveal time is refused rather than saved as none")]
    public async Task Save_ShouldRefuse_WhenRevealTimeIsUnfinished()
    {
        // Arrange
        SetupTournament(WithPattern(FutureReveal));
        SetupToLocal();
        var cut = Render();
        var input = cut.FindComponent<NebaDateTimeInput>();
        await cut.InvokeAsync(() => input.Instance.NotifySegmentsChanged("01", "15", "2099", "06", "0", "PM"));

        // Act
        await cut.Find(".lane-pattern-save").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("date and time, or clear it.");
        _tournamentsApi.Verify(
            x => x.SetTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<SetTournamentOilPatternRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "A cleared reveal time saves as none and says the pattern was saved")]
    public async Task Save_ShouldSendNoRevealTime_WhenItIsCleared()
    {
        // Arrange
        SetupTournament(WithPattern(FutureReveal));
        SetupToLocal();
        SetTournamentOilPatternRequest? sent = null;
        using var response = Success();
        _tournamentsApi
            .Setup(x => x.SetTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<SetTournamentOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, SetTournamentOilPatternRequest, CancellationToken>((_, request, _) => sent = request)
            .ReturnsAsync(response);
        var cut = Render();
        var input = cut.FindComponent<NebaDateTimeInput>();
        await cut.InvokeAsync(() => input.Instance.NotifySegmentsChanged("", "", "", "", "", ""));

        // Act
        await cut.Find(".lane-pattern-save").ClickAsync();

        // Assert
        sent.ShouldNotBeNull();
        sent.Pattern.RevealDateTime.ShouldBeNull();
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Title.ShouldBe("Pattern Saved");
    }

    [Fact(DisplayName = "A removal reloads the page and says the pattern was removed")]
    public void Remove_ShouldReloadAndSayRemoved_WhenConfirmed()
    {
        // Arrange
        SetupTournament(WithPattern(reveal: null));
        using var response = Success();
        _tournamentsApi
            .Setup(x => x.RemoveTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var cut = Render();
        cut.Find(".lane-pattern-remove").Click();
        SetupTournament(TournamentDetailResponseFactory.Create());

        // Act
        cut.Find(".confirm-action-modal-confirm").Click();

        // Assert
        cut.FindAll(".pattern.empty").Count.ShouldBe(1);
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Title.ShouldBe("Pattern Removed");
    }

    [Fact(DisplayName = "A refused removal shows the reason and keeps the pattern")]
    public void Remove_ShouldShowError_WhenApiRefuses()
    {
        // Arrange
        SetupTournament(WithPattern(reveal: null));
        using var response = Failure();
        _tournamentsApi
            .Setup(x => x.RemoveTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var cut = Render();
        cut.Find(".lane-pattern-remove").Click();

        // Act
        cut.Find(".confirm-action-modal-confirm").Click();

        // Assert
        cut.Markup.ShouldContain("Not Removed");
        cut.Markup.ShouldNotContain("Not Saved");
        cut.FindAll(".lane-pattern-remove").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A library that cannot be read is reported")]
    public void Render_ShouldSayPatternsNotLoaded_WhenListFails()
    {
        // Arrange
        using var response = new StubApiResponse<CollectionResponse<OilPatternSummaryResponse>>
        {
            IsSuccessStatusCode = false,
            StatusCode = HttpStatusCode.InternalServerError
        };
        _oilPatternsApi.Setup(x => x.ListOilPatternsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);
        SetupTournament(TournamentDetailResponseFactory.Create());

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain("Patterns Not Loaded");
    }

    [Fact(DisplayName = "A pattern added on the page goes to the library and is the one saved")]
    public async Task Save_ShouldSendNewPattern_WhenItWasAddedOnThePage()
    {
        // Arrange
        SetupTournament(TournamentDetailResponseFactory.Create());
        var created = CreatedOilPatternResponseFactory.Create(oilPatternId: "01J7ZK8X6ZQJ8V3F8N9T9C9R2F");
        using var createdResponse = new StubApiResponse<CreatedOilPatternResponse>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = created
        };
        _oilPatternsApi
            .Setup(x => x.CreateOilPatternAsync(It.IsAny<CreateOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdResponse);
        SetTournamentOilPatternRequest? sent = null;
        using var response = Success();
        _tournamentsApi
            .Setup(x => x.SetTournamentOilPatternAsync(It.IsAny<string>(), It.IsAny<SetTournamentOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, SetTournamentOilPatternRequest, CancellationToken>((_, request, _) => sent = request)
            .ReturnsAsync(response);
        var cut = Render();
        await cut.FindAll("button").First(b => b.TextContent.Trim() == "Add new").ClickAsync();
        await cut.Find("#new-pattern-name").ChangeAsync(new ChangeEventArgs { Value = "Bermuda Wedge" });
        await cut.Find("#new-pattern-length").ChangeAsync(new ChangeEventArgs { Value = "44" });
        await cut.Find("#new-pattern-volume").ChangeAsync(new ChangeEventArgs { Value = "25" });
        await cut.Find("#new-pattern-left").ChangeAsync(new ChangeEventArgs { Value = "6" });
        await cut.Find("#new-pattern-right").ChangeAsync(new ChangeEventArgs { Value = "4" });
        await cut.Find("form").SubmitAsync();

        // Act
        await cut.Find(".lane-pattern-save").ClickAsync();

        // Assert
        sent.ShouldNotBeNull();
        sent.Pattern.OilPatternId.ShouldBe(created.OilPatternId);
    }

    [Theory(DisplayName = "Add new should follow the Create permission")]
    [InlineData(true, TestDisplayName = "With it")]
    [InlineData(false, TestDisplayName = "Without it")]
    public void Render_ShouldOfferAddNew_OnlyWithCreatePermission(bool hasPermission)
    {
        // Arrange
        _authorization.SetPolicies(hasPermission ? [Permissions.CreateOilPatterns.PolicyName] : []);
        SetupTournament(TournamentDetailResponseFactory.Create());

        // Act
        var cut = Render();

        // Assert
        cut.FindAll("button").Any(b => b.TextContent.Trim() == "Add new").ShouldBe(hasPermission);
    }

    [Fact(DisplayName = "Two saved patterns are spoken of in the plural")]
    public void Render_ShouldUsePlural_WhenTwoPatternsAreSet()
    {
        // Arrange
        SetupTournament(TournamentDetailResponseFactory.Create(oilPatterns:
        [
            TournamentDetailOilPatternResponseFactory.Create(),
            TournamentDetailOilPatternResponseFactory.Create()
        ]));

        // Act
        var cut = Render();

        // Assert
        cut.Markup.ShouldContain(" are set for this tournament.");
    }

    [Fact(DisplayName = "Saving while a new pattern is typed but not added saves nothing and says what to do")]
    public async Task Save_ShouldRefuse_WhenNewPatternIsNotAdded()
    {
        // Arrange
        SetupTournament(WithPattern(reveal: null));
        var cut = Render();
        await cut.FindAll("button").First(b => b.TextContent.Trim() == "Add new").ClickAsync();
        await cut.Find("#new-pattern-name").ChangeAsync(new ChangeEventArgs { Value = "Bermuda Wedge" });

        // Act
        await cut.Find(".lane-pattern-save").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("to add the new pattern first");
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
    }

    [Fact(DisplayName = "A reveal time the clocks skip is refused with a message")]
    public async Task Save_ShouldShowError_WhenRevealTimeDoesNotExist()
    {
        // Arrange
        SetupTournament(WithPattern(reveal: null));
        var entered = new DateTime(2027, 3, 14, 2, 30, 0, DateTimeKind.Unspecified);
        _timeZone.Setup(s => s.ToUtcAsync(entered)).ThrowsAsync(new ArgumentException("The time is invalid."));
        var cut = Render();
        await EnterRevealAsync(cut, entered);

        // Act
        await cut.Find(".lane-pattern-save").ClickAsync();

        // Assert
        cut.Markup.ShouldContain("because the clocks move forward");
    }
}