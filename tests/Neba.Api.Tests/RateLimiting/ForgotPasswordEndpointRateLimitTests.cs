using System.Net;
using System.Net.Http.Json;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Security.Password.ForgotPassword;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.RateLimiting;

[IntegrationTest]
[Component("Api.RateLimiting")]
public sealed class ForgotPasswordEndpointRateLimitTests : IAsyncLifetime
{
    private readonly Mock<NebaMessaging.ICommandHandler<ForgotPasswordCommand>> _handler = new(MockBehavior.Strict);
    private RateLimitedEndpointHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<ForgotPasswordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _host = await RateLimitedEndpointHost.StartAsync(
            "PasswordRecovery",
            services => services.AddSingleton(_handler.Object),
            typeof(ForgotPasswordEndpoint),
            typeof(ForgotPasswordRequestValidator));
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    [Fact(DisplayName = "POST /security/password/forgot should return 429 once its own limit is used up")]
    public async Task ForgotPassword_ShouldReturn429_WhenItsOwnLimitIsExceeded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var uri = new Uri("/security/password/forgot", UriKind.Relative);
        var request = ForgotPasswordRequestFactory.Create();
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= RateLimitedEndpointHost.PermitLimit; attempt++)
        {
            using var response = await _host.Client.PostAsJsonAsync(uri, request, ct);
            statuses.Add(response.StatusCode);
        }

        // Assert
        statuses.ShouldBe([HttpStatusCode.NoContent, HttpStatusCode.NoContent, HttpStatusCode.TooManyRequests]);
        _handler.Verify(
            h => h.HandleAsync(It.IsAny<ForgotPasswordCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(RateLimitedEndpointHost.PermitLimit));
    }
}