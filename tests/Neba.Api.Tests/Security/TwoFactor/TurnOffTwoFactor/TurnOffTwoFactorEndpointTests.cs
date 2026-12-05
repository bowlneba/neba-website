using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Neba.Api.Security;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.TurnOffTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Security.TwoFactor.TurnOffTwoFactor;

[UnitTest]
[Component("Security")]
public sealed class TurnOffTwoFactorEndpointTests
{
    private static readonly Ulid CallerId = Ulid.Parse("01000000000000000000000001", CultureInfo.InvariantCulture);

    private readonly Mock<NebaMessaging.ICommandHandler<TurnOffTwoFactorCommand, TurnOffTwoFactorDto>> _handler = new(MockBehavior.Strict);

    private TurnOffTwoFactorEndpoint CreateEndpoint(bool signedIn = true)
    {
        var endpoint = Factory.Create<TurnOffTwoFactorEndpoint>(_handler.Object);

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
        var request = TurnOffTwoFactorRequestFactory.Create();
        _handler
            .Setup(h => h.HandleAsync(
                It.Is<TurnOffTwoFactorCommand>(c =>
                    c.UserId == CallerId
                    && c.Password == request.Proof.Password
                    && c.Code == request.Proof.Code
                    && c.IsRecoveryCode == request.Proof.IsRecoveryCode),
                ct))
            .ReturnsAsync(TurnOffTwoFactorDtoFactory.Create(NewSessionFactory.Create(userId: CallerId)));
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return 204 when two-factor was already off")]
    public async Task HandleAsync_ShouldReturn204_WhenAlreadyOff()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<TurnOffTwoFactorCommand>(), ct))
            .ReturnsAsync(TurnOffTwoFactorDtoFactory.CreateAlreadyOff());
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(TurnOffTwoFactorRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
    }

    [Fact(DisplayName = "HandleAsync should return 401 when the token names no user")]
    public async Task HandleAsync_ShouldReturn401_WhenTokenNamesNoUser()
    {
        // Arrange
        var endpoint = CreateEndpoint(signedIn: false);

        // Act
        await endpoint.HandleAsync(TurnOffTwoFactorRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(401);
    }

    [Theory(DisplayName = "HandleAsync should answer each refusal with its status")]
    [InlineData("TwoFactor.LockedOut", 409, TestDisplayName = "Locked")]
    [InlineData("TwoFactor.IncorrectPassword", 422, TestDisplayName = "Wrong password")]
    [InlineData("TwoFactor.IncorrectCode", 422, TestDisplayName = "Wrong code")]
    [InlineData("TwoFactor.UserNotFound", 401, TestDisplayName = "No user")]
    public async Task HandleAsync_ShouldAnswerTheStatus_ForARefusal(string errorCode, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        Error[] errors = [TwoFactorErrors.LockedOut, TwoFactorErrors.IncorrectPassword, TwoFactorErrors.IncorrectCode, TwoFactorErrors.UserNotFound];
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<TurnOffTwoFactorCommand>(), ct))
            .ReturnsAsync(errors.Single(e => e.Code == errorCode));
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(TurnOffTwoFactorRequestFactory.Create(), ct);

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

    [Fact(DisplayName = "Configure should register a DELETE to me/two-factor for any signed-in user")]
    public void Configure_ShouldRegisterAnAuthenticatedRoute()
    {
        // Arrange & Act
        var endpoint = CreateEndpoint(signedIn: false);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("DELETE");
        endpoint.Definition.Routes.ShouldContain(r => r.Contains("me/two-factor"));
        endpoint.Definition.PreBuiltUserPolicies.ShouldNotBeNull().ShouldContain(SecurityConfiguration.AuthenticatedPolicy);
    }
}