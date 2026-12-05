using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Neba.Api.Security;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.GetTwoFactorStatus;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Security.TwoFactor.GetTwoFactorStatus;

[UnitTest]
[Component("Security")]
public sealed class GetTwoFactorStatusEndpointTests
{
    private static readonly Ulid CallerId = Ulid.Parse("01000000000000000000000001", CultureInfo.InvariantCulture);

    private readonly Mock<NebaMessaging.IQueryHandler<GetTwoFactorStatusQuery, ErrorOr<TwoFactorStatusDto>>> _handler
        = new(MockBehavior.Strict);

    private GetTwoFactorStatusEndpoint CreateEndpoint(bool signedIn = true)
    {
        var endpoint = Factory.Create<GetTwoFactorStatusEndpoint>(_handler.Object);

        if (signedIn)
        {
            endpoint.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(JwtRegisteredClaimNames.Sub, CallerId.ToString())]));
        }

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should return the status of the user named by the token")]
    public async Task HandleAsync_ShouldReturnTheCallersStatus()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.Is<GetTwoFactorStatusQuery>(q => q.UserId == CallerId), ct))
            .ReturnsAsync(TwoFactorStatusDtoFactory.Create());
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return 401 when the token names no user")]
    public async Task HandleAsync_ShouldReturn401_WhenTokenNamesNoUser()
    {
        // Arrange
        var endpoint = CreateEndpoint(signedIn: false);

        // Act
        await endpoint.HandleAsync(TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(401);
    }

    [Fact(DisplayName = "HandleAsync should return 401 when the token's user no longer exists")]
    public async Task HandleAsync_ShouldReturn401_WhenUserNoLongerExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<GetTwoFactorStatusQuery>(), ct))
            .ReturnsAsync(TwoFactorErrors.UserNotFound);
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(401);
    }

    [Fact(DisplayName = "Configure should register a GET to me/two-factor for any signed-in user")]
    public void Configure_ShouldRegisterAnAuthenticatedGet()
    {
        // Arrange & Act
        var endpoint = CreateEndpoint(signedIn: false);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain(r => r.Contains("me/two-factor"));
        endpoint.Definition.PreBuiltUserPolicies.ShouldNotBeNull().ShouldContain(SecurityConfiguration.AuthenticatedPolicy);
    }
}