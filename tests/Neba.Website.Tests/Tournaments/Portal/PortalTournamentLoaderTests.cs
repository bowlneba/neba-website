using System.Net;

using Bunit;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;

using Refit;
using Refit.Testing;

using TestContext = Xunit.TestContext;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.PortalTournamentLoader")]
public sealed class PortalTournamentLoaderTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly PortalTournamentLoader _loader;

    public PortalTournamentLoaderTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(provider => provider.GetTimestamp()).Returns(0L);
        stopwatch.Setup(provider => provider.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _loader = new PortalTournamentLoader(
            new ApiExecutor(stopwatch.Object, _ctx.Services.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance),
            _api.Object);
    }

    public void Dispose() => _ctx.Dispose();

    private void Answer(HttpStatusCode status, TournamentDetailResponse? tournament = null, ApiException? error = null)
        => _api
            .Setup(api => api.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<TournamentDetailResponse>
            {
                IsSuccessStatusCode = status == HttpStatusCode.OK,
                StatusCode = status,
                Content = tournament,
                Error = error,
            });

    [Fact(DisplayName = "Should give the tournament's facts, with its own logo")]
    public async Task GetAsync_ShouldReturnTournament_WhenFound()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create(
            name: "Winter Singles",
            startDate: new DateOnly(2027, 1, 16),
            endDate: new DateOnly(2027, 1, 17),
            logoUrl: new Uri("https://example.com/logo.png"),
            bowlingCenter: TournamentDetailBowlingCenterResponseFactory.Create()));

        // Act
        var result = await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        result.Value.ShouldBe(PortalTournamentFactory.Create(
            id: Id,
            name: "Winter Singles",
            logoSrc: "https://example.com/logo.png",
            bowlingCenterName: TournamentDetailBowlingCenterResponseFactory.ValidName,
            bowlingCenterCity: TournamentDetailBowlingCenterResponseFactory.ValidCity,
            bowlingCenterState: TournamentDetailBowlingCenterResponseFactory.ValidState));
    }

    [Fact(DisplayName = "Should use the image for its type when the tournament has no logo")]
    public async Task GetAsync_ShouldUseTypeImage_WhenThereIsNoLogo()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create(tournamentType: TournamentType.Doubles));

        // Act
        var result = await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        result.Value.LogoSrc.ShouldBe("/images/neba-doubles.jpg");
    }

    [Fact(DisplayName = "Two reads of one tournament should make one call, and another tournament a second")]
    public async Task GetAsync_ShouldCallOnce_WhenReadTwice()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create());

        // Act
        await _loader.GetAsync(Id, TestContext.Current.CancellationToken);
        await _loader.GetAsync(Id, TestContext.Current.CancellationToken);
        await _loader.GetAsync("another", TestContext.Current.CancellationToken);

        // Assert
        _api.Verify(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(api => api.GetTournamentAsync("another", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A read while the first call is still out should share it")]
    public async Task GetAsync_ShouldShareCall_WhenFirstIsStillOut()
    {
        // Arrange
        var answer = new TaskCompletionSource<IApiResponse<TournamentDetailResponse>>();
        _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>())).Returns(answer.Task);

        // Act
        var first = _loader.GetAsync(Id, TestContext.Current.CancellationToken);
        var second = _loader.GetAsync(Id, TestContext.Current.CancellationToken);
        using var response = new StubApiResponse<TournamentDetailResponse>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = TournamentDetailResponseFactory.Create(),
        };
        answer.SetResult(response);
        var results = await Task.WhenAll(first, second);

        // Assert
        results[1].Value.ShouldBe(results[0].Value);
        _api.Verify(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A failed load should not be kept")]
    public async Task GetAsync_ShouldCallAgain_WhenFirstFailed()
    {
        // Arrange
        Answer(HttpStatusCode.InternalServerError);
        await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Act
        await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        _api.Verify(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "A fresh load should call again")]
    public async Task LoadAsync_ShouldCallAgain_WhenAlreadyLoaded()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create());
        await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Act
        await _loader.LoadAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        _api.Verify(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "Should say not found when there is no such tournament")]
    public async Task GetAsync_ShouldReturnNotFound_WhenApiAnswers404()
    {
        // Arrange
        Answer(HttpStatusCode.NotFound);

        // Act
        var result = await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "Should say not found when the ID is not one")]
    public async Task GetAsync_ShouldReturnNotFound_WhenApiRefusesId()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("https://api.example.com/tournaments/abc"));
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("""{"detail":"Tournament ID must be 26 characters."}""", System.Text.Encoding.UTF8, "application/problem+json"),
        };
        Answer(HttpStatusCode.BadRequest, error: await ApiException.Create(request, HttpMethod.Get, response, new RefitSettings()));

        // Act
        var result = await _loader.GetAsync("abc", TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "Should fail, and not say not found, when the API is down")]
    public async Task GetAsync_ShouldReturnFailure_WhenApiFails()
    {
        // Arrange
        Answer(HttpStatusCode.InternalServerError);

        // Act
        var result = await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.Failure);
    }
}