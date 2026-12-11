using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Security.TwoFactor.VerifyTwoFactorCode;

[UnitTest]
[Component("Security")]
public sealed class VerifyTwoFactorCodeEndpointTests
{
    private static readonly Ulid CallerId = Ulid.Parse("01000000000000000000000001", CultureInfo.InvariantCulture);

    private readonly Mock<NebaMessaging.ICommandHandler<VerifyTwoFactorCodeCommand, VerifyTwoFactorCodeDto>> _handler
        = new(MockBehavior.Strict);

    private VerifyTwoFactorCodeEndpoint CreateEndpoint(bool signedIn = true)
    {
        var endpoint = Factory.Create<VerifyTwoFactorCodeEndpoint>(_handler.Object);

        if (signedIn)
        {
            endpoint.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(JwtRegisteredClaimNames.Sub, CallerId.ToString())]));
        }

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should act on the token's user and return the new session")]
    public async Task HandleAsync_ShouldActOnTheCaller_AndReturnTheSession()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = VerifyTwoFactorCodeRequestFactory.Create(isRecoveryCode: true);
        _handler
            .Setup(h => h.HandleAsync(
                It.Is<VerifyTwoFactorCodeCommand>(c =>
                    c.UserId == CallerId
                    && c.Code == request.Verification.Code
                    && c.IsRecoveryCode),
                ct))
            .ReturnsAsync(VerifyTwoFactorCodeDtoFactory.Create(userId: CallerId));
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should answer 401 when the token names no user")]
    public async Task HandleAsync_ShouldAnswer401_WhenThereIsNoUser()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endpoint = CreateEndpoint(signedIn: false);

        // Act
        await endpoint.HandleAsync(VerifyTwoFactorCodeRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(401);
    }

    [Theory(DisplayName = "HandleAsync should answer each refusal with its status")]
    [InlineData("TwoFactor.NotOn", 409, TestDisplayName = "Two-factor off")]
    [InlineData("TwoFactor.LockedOut", 409, TestDisplayName = "Locked")]
    [InlineData("TwoFactor.IncorrectCode", 422, TestDisplayName = "Wrong code")]
    [InlineData("TwoFactor.UserNotFound", 401, TestDisplayName = "User gone")]
    public async Task HandleAsync_ShouldAnswerTheStatus_ForARefusal(string errorCode, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        Error[] errors = [TwoFactorErrors.NotOn, TwoFactorErrors.LockedOut, TwoFactorErrors.IncorrectCode, TwoFactorErrors.UserNotFound];
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<VerifyTwoFactorCodeCommand>(), ct))
            .ReturnsAsync(errors.Single(e => e.Code == errorCode));
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(VerifyTwoFactorCodeRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);

        if (status != 401)
        {
            var failure = endpoint.ValidationFailures.ShouldHaveSingleItem();
            failure.ErrorCode.ShouldBe(errorCode);
            failure.PropertyName.ShouldBe(status == 409 ? "generalErrors" : "code");
        }
    }

    [Fact(DisplayName = "Configure should register an authenticated POST to me/two-factor/verifications")]
    public void Configure_ShouldRegisterAnAuthenticatedPost()
    {
        // Arrange & Act
        var endpoint = CreateEndpoint();

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain(r => r.Contains("me/two-factor/verifications"));
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }
}
