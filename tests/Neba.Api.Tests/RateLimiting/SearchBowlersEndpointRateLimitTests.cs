using System.Net;
using System.Security.Claims;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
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
            services => services
                .AddSingleton(_handler.Object)
                .AddSingleton<IStartupFilter, SignInFromHeader>(),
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

    [Fact(DisplayName = "A signed-in caller should not share the anonymous search limit of their address")]
    public async Task SearchBowlers_ShouldGiveASignedInCallerTheirOwnLimit()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var uri = new Uri("/bowlers?name=smith", UriKind.Relative);
        for (var attempt = 0; attempt <= RateLimitedEndpointHost.PermitLimit; attempt++)
        {
            using var anonymous = await _host.Client.GetAsync(uri, ct);
        }

        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= RateLimitedEndpointHost.PermitLimit; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Add(SignInFromHeader.Name, "staff-1");
            using var response = await _host.Client.SendAsync(request, ct);
            statuses.Add(response.StatusCode);
        }

        // Assert
        statuses.ShouldAllBe(status => status == HttpStatusCode.OK);
    }

    // The host runs no authentication, so this sets the user the limiter reads.
    private sealed class SignInFromHeader : IStartupFilter
    {
        public const string Name = "X-Test-User";

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
            => app =>
            {
                app.Use((context, following) =>
                {
                    if (context.Request.Headers[Name].FirstOrDefault() is { } userId)
                    {
                        context.User = new ClaimsPrincipal(
                            new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "Test"));
                    }

                    return following(context);
                });
                next(app);
            };
    }
}