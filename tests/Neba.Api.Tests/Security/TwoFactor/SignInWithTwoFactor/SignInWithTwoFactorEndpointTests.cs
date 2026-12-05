using System.Globalization;

using ErrorOr;

using FastEndpoints;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Security.TwoFactor.SignInWithTwoFactor;

[UnitTest]
[Component("Security")]
public sealed class SignInWithTwoFactorEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<SignInWithTwoFactorCommand, SignInWithTwoFactorDto>> _handler
        = new(MockBehavior.Strict);

    private SignInWithTwoFactorEndpoint CreateEndpoint()
        => Factory.Create<SignInWithTwoFactorEndpoint>(_handler.Object);

    [Fact(DisplayName = "HandleAsync should pass the request to the handler and return its session")]
    public async Task HandleAsync_ShouldReturnTheSession_WhenTheCodeIsAccepted()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = SignInWithTwoFactorRequestFactory.Create(isRecoveryCode: true);
        _handler
            .Setup(h => h.HandleAsync(
                It.Is<SignInWithTwoFactorCommand>(c =>
                    c.UserId == Ulid.Parse(request.SignIn.UserId, CultureInfo.InvariantCulture)
                    && c.Challenge == request.SignIn.Challenge
                    && c.Code == request.SignIn.Code
                    && c.IsRecoveryCode),
                ct))
            .ReturnsAsync(SignInWithTwoFactorDtoFactory.Create(
                userId: Ulid.Parse(SignInWithTwoFactorRequestFactory.ValidUserId, CultureInfo.InvariantCulture)));
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Theory(DisplayName = "HandleAsync should answer each refusal with its status")]
    [InlineData("TwoFactor.InvalidChallenge", 401, TestDisplayName = "Bad challenge")]
    [InlineData("TwoFactor.LockedOut", 409, TestDisplayName = "Locked")]
    [InlineData("TwoFactor.IncorrectCode", 422, TestDisplayName = "Wrong code")]
    public async Task HandleAsync_ShouldAnswerTheStatus_ForARefusal(string errorCode, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        Error[] errors = [TwoFactorErrors.InvalidChallenge, TwoFactorErrors.LockedOut, TwoFactorErrors.IncorrectCode];
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<SignInWithTwoFactorCommand>(), ct))
            .ReturnsAsync(errors.Single(e => e.Code == errorCode));
        var endpoint = CreateEndpoint();

        // Act
        await endpoint.HandleAsync(SignInWithTwoFactorRequestFactory.Create(), ct);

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

    [Fact(DisplayName = "Configure should register an anonymous POST to login/two-factor")]
    public void Configure_ShouldRegisterAnAnonymousPost()
    {
        // Arrange & Act
        var endpoint = CreateEndpoint();

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain(r => r.Contains("login/two-factor"));
        endpoint.Definition.AnonymousVerbs.ShouldNotBeNull().ShouldNotBeEmpty();
    }
}