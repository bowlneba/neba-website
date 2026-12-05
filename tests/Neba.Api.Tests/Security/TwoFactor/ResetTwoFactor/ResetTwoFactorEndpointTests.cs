using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Neba.Api.Contracts.Security;
using Neba.Api.Security.TwoFactor.ResetTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Security.TwoFactor.ResetTwoFactor;

[UnitTest]
[Component("Security")]
public sealed class ResetTwoFactorEndpointTests
{
    private static readonly Ulid CallerId = Ulid.Parse("01000000000000000000000002", CultureInfo.InvariantCulture);

    private readonly Mock<NebaMessaging.ICommandHandler<ResetTwoFactorCommand, Deleted>> _handler = new(MockBehavior.Strict);

    private ResetTwoFactorEndpoint CreateEndpoint(bool signedIn = true)
    {
        var endpoint = Factory.Create<ResetTwoFactorEndpoint>(_handler.Object);

        if (signedIn)
        {
            endpoint.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(JwtRegisteredClaimNames.Sub, CallerId.ToString())]));
        }

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should reset the named user as the caller and return 204")]
    public async Task HandleAsync_ShouldReturn204_WhenTheResetIsAllowed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = ResetTwoFactorRequestFactory.Create();
        _handler
            .Setup(h => h.HandleAsync(
                It.Is<ResetTwoFactorCommand>(c =>
                    c.UserId == Ulid.Parse(request.UserId, CultureInfo.InvariantCulture)
                    && c.CallerUserId == CallerId),
                ct))
            .ReturnsAsync(Result.Deleted);
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
    }

    [Theory(DisplayName = "HandleAsync should return 403 for each refusal")]
    [InlineData("ResetTwoFactor.OwnAccount", TestDisplayName = "Own account")]
    [InlineData("ResetTwoFactor.AdminOnly", TestDisplayName = "Admin target")]
    public async Task HandleAsync_ShouldReturn403_ForARefusal(string errorCode)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        Error[] errors = [ResetTwoFactorErrors.OwnAccount, ResetTwoFactorErrors.AdminOnly];
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<ResetTwoFactorCommand>(), ct))
            .ReturnsAsync(errors.Single(e => e.Code == errorCode));
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(ResetTwoFactorRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(403);
        var failure = endpoint.ValidationFailures.ShouldHaveSingleItem();
        failure.PropertyName.ShouldBe("generalErrors");
        failure.ErrorCode.ShouldBe(errorCode);
    }

    [Fact(DisplayName = "HandleAsync should return 401 when the token names no user")]
    public async Task HandleAsync_ShouldReturn401_WhenTokenNamesNoUser()
    {
        // Arrange
        var endpoint = CreateEndpoint(signedIn: false);

        // Act
        await endpoint.HandleAsync(ResetTwoFactorRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(401);
    }

    [Fact(DisplayName = "Configure should register a DELETE guarded by System.EditUser")]
    public void Configure_ShouldRequireEditUser()
    {
        // Arrange & Act
        var endpoint = CreateEndpoint(signedIn: false);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("DELETE");
        endpoint.Definition.Routes.ShouldContain(r => r.Contains("users/{userId}/two-factor"));
        endpoint.Definition.PreBuiltUserPolicies.ShouldNotBeNull().ShouldContain(Permissions.EditUser.PolicyName);
    }
}