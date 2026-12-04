using System.Net;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Features.Bowlers.SearchBowlers;
using Neba.TestFactory.Attributes;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.RateLimiting;

[IntegrationTest]
[Component("Api.RateLimiting")]
public sealed class SearchBowlersEndpointRateLimitTests : IAsyncLifetime
{
    private readonly Mock<NebaMessaging.IQueryHandler<SearchBowlersQuery, IReadOnlyCollection<BowlerSearchSummary>>> _handler
        = new(MockBehavior.Strict);

    private RateLimitedEndpointHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<SearchBowlersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _host = await RateLimitedEndpointHost.StartAsync(
            "BowlerSearch",
            services => services.AddSingleton(_handler.Object),
            typeof(SearchBowlersEndpoint),
            typeof(SearchBowlersRequestValidator));
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    [Fact(DisplayName = "GET /bowlers should return 429 once the bowler search limit is used up")]
    public async Task SearchBowlers_ShouldReturn429_WhenItsOwnLimitIsExceeded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var uri = new Uri("/bowlers?name=smith", UriKind.Relative);
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= RateLimitedEndpointHost.PermitLimit; attempt++)
        {
            using var response = await _host.Client.GetAsync(uri, ct);
            statuses.Add(response.StatusCode);
        }

        // Assert
        statuses.ShouldBe([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests]);
        _handler.Verify(
            h => h.HandleAsync(It.IsAny<SearchBowlersQuery>(), It.IsAny<CancellationToken>()),
            Times.Exactly(RateLimitedEndpointHost.PermitLimit));
    }
}