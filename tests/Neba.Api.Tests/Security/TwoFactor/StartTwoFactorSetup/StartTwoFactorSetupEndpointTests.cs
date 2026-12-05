using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Neba.Api.Security;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.StartTwoFactorSetup;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Security.TwoFactor.StartTwoFactorSetup;

[UnitTest]
[Component("Security")]
public sealed class StartTwoFactorSetupEndpointTests
{
    private static readonly Ulid CallerId = Ulid.Parse("01000000000000000000000001", CultureInfo.InvariantCulture);

    private readonly Mock<NebaMessaging.ICommandHandler<StartTwoFactorSetupCommand, TwoFactorSetupDto>> _handler = new(MockBehavior.Strict);

    private StartTwoFactorSetupEndpoint CreateEndpoint(bool signedIn = true)
    {
        var endpoint = Factory.Create<StartTwoFactorSetupEndpoint>(_handler.Object);

        if (signedIn)
        {
            endpoint.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(JwtRegisteredClaimNames.Sub, CallerId.ToString())]));
        }

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should act on the token's user and return the result")]
    public async Task HandleAsync_ShouldActOnTheCaller_AndReturnTheResult()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = StartTwoFactorSetupRequestFactory.Create();
        _handler
            .Setup(h => h.HandleAsync(
                It.Is<StartTwoFactorSetupCommand>(c => c.UserId == CallerId && c.Password == request.Setup.Password),
                ct))
            .ReturnsAsync(TwoFactorSetupDtoFactory.Create());
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return 401 when the token names no user")]
    public async Task HandleAsync_ShouldReturn401_WhenTokenNamesNoUser()
    {
        // Arrange
        var endpoint = CreateEndpoint(signedIn: false);

        // Act
        await endpoint.HandleAsync(StartTwoFactorSetupRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(401);
    }

    [Theory(DisplayName = "HandleAsync should answer each refusal with its status")]
    [InlineData("TwoFactor.AlreadyOn", 409, TestDisplayName = "Already on")]
    [InlineData("TwoFactor.LockedOut", 409, TestDisplayName = "Locked")]
    [InlineData("TwoFactor.IncorrectPassword", 422, TestDisplayName = "Wrong password")]
    [InlineData("TwoFactor.UserNotFound", 401, TestDisplayName = "No user")]
    public async Task HandleAsync_ShouldAnswerTheStatus_ForARefusal(string errorCode, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        Error[] errors = [TwoFactorErrors.AlreadyOn, TwoFactorErrors.LockedOut, TwoFactorErrors.IncorrectPassword, TwoFactorErrors.UserNotFound];
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<StartTwoFactorSetupCommand>(), ct))
            .ReturnsAsync(errors.Single(e => e.Code == errorCode));
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(StartTwoFactorSetupRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);

        if (status != 401)
        {
            var failure = endpoint.ValidationFailures.ShouldHaveSingleItem();
            failure.ErrorCode.ShouldBe(errorCode);
            var fieldWhenInput = errorCode == "TwoFactor.IncorrectPassword" ? "password" : "code";
            failure.PropertyName.ShouldBe(status == 409 ? "generalErrors" : fieldWhenInput);
        }
    }

    [Fact(DisplayName = "Configure should register a POST to me/two-factor/authenticator-key for any signed-in user")]
    public void Configure_ShouldRegisterAnAuthenticatedRoute()
    {
        // Arrange & Act
        var endpoint = CreateEndpoint(signedIn: false);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain(r => r.Contains("me/two-factor/authenticator-key"));
        endpoint.Definition.PreBuiltUserPolicies.ShouldNotBeNull().ShouldContain(SecurityConfiguration.AuthenticatedPolicy);
    }
}