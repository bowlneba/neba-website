using System.Net;
using System.Net.Http.Json;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.RateLimiting;

[IntegrationTest]
[Component("Api.RateLimiting")]
public sealed class TwoFactorSignInEndpointRateLimitTests : IAsyncLifetime
{
    private readonly Mock<NebaMessaging.ICommandHandler<SignInWithTwoFactorCommand, SignInWithTwoFactorDto>> _handler
        = new(MockBehavior.Strict);

    private RateLimitedEndpointHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<SignInWithTwoFactorCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SignInWithTwoFactorDtoFactory.Create());

        _host = await RateLimitedEndpointHost.StartAsync(
            "TwoFactorSignIn",
            services => services.AddSingleton(_handler.Object),
            typeof(SignInWithTwoFactorEndpoint),
            typeof(SignInWithTwoFactorRequestValidator));
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    [Fact(DisplayName = "POST /security/login/two-factor should return 429 once its own limit is used up")]
    public async Task SignInWithTwoFactor_ShouldReturn429_WhenItsOwnLimitIsExceeded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var uri = new Uri("/security/login/two-factor", UriKind.Relative);
        var request = SignInWithTwoFactorRequestFactory.Create();
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= RateLimitedEndpointHost.PermitLimit; attempt++)
        {
            using var response = await _host.Client.PostAsJsonAsync(uri, request, ct);
            statuses.Add(response.StatusCode);
        }

        // Assert
        statuses.ShouldBe([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests]);
        _handler.Verify(
            h => h.HandleAsync(It.IsAny<SignInWithTwoFactorCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(RateLimitedEndpointHost.PermitLimit));
    }

    [Fact(DisplayName = "POST /security/login/two-factor should allow ten tries in five minutes by default")]
    public async Task SignInWithTwoFactor_ShouldAllowTenTries_ByDefault()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var uri = new Uri("/security/login/two-factor", UriKind.Relative);
        var request = SignInWithTwoFactorRequestFactory.Create();
        var host = await RateLimitedEndpointHost.StartAsync(
            null,
            services => services.AddSingleton(_handler.Object),
            typeof(SignInWithTwoFactorEndpoint),
            typeof(SignInWithTwoFactorRequestValidator));
        var statuses = new List<HttpStatusCode>();
        TimeSpan? retryAfter = null;

        // Act
        for (var attempt = 0; attempt <= 10; attempt++)
        {
            using var response = await host.Client.PostAsJsonAsync(uri, request, ct);
            statuses.Add(response.StatusCode);
            retryAfter = response.Headers.RetryAfter?.Delta;
        }

        await host.StopAsync();

        // Assert
        statuses.Take(10).ShouldAllBe(status => status == HttpStatusCode.OK);
        statuses[10].ShouldBe(HttpStatusCode.TooManyRequests);
        retryAfter.ShouldNotBeNull().ShouldBeInRange(TimeSpan.FromSeconds(240), TimeSpan.FromSeconds(300));
    }
}
