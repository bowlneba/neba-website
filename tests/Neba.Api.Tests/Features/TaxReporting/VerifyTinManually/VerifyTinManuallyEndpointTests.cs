using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Contracts.TaxReporting.VerifyTinManually;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.VerifyTinManually;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.VerifyTinManually;

[UnitTest]
[Component("TaxReporting")]
public sealed class VerifyTinManuallyEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<VerifyTinManuallyCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    private static VerifyTinManuallyRequest Request(string reason = "Because")
        => new()
        {
            BowlerId = "01JSTX1234567890ABCDEFGHJK",
            Verification = new VerifyTinManuallyInput { Reason = reason, Version = 7 }
        };

    [Fact(DisplayName = "Configure should register a PUT route that needs a recent two-factor code")]
    public void Configure_ShouldRegisterMfaProtectedPutRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<VerifyTinManuallyEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/tax-profiles/{bowlerId}/manual-verification");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["MfaPermission:Tax.VerifyTin"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Theory(DisplayName = "HandleAsync should record the caller's email, or unknown")]
    [InlineData("staff@example.com", "staff@example.com", TestDisplayName = "Email claim")]
    [InlineData(null, "unknown", TestDisplayName = "No email claim")]
    public async Task HandleAsync_ShouldMapCommand(string? email, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        VerifyTinManuallyCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<VerifyTinManuallyCommand>(), ct))
            .Callback((VerifyTinManuallyCommand command, CancellationToken _) => captured = command)
            .ReturnsAsync((ErrorOr<Updated>)Result.Updated);
        var endpoint = Factory.Create<VerifyTinManuallyEndpoint>(
            context => context.User = new ClaimsPrincipal(new ClaimsIdentity(email is null ? [] : [new Claim("email", email)])),
            handler.Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        var command = captured.ShouldNotBeNull();
        command.BowlerId.Value.ToString().ShouldBe("01JSTX1234567890ABCDEFGHJK");
        command.Reason.ShouldBe("Because");
        command.Version.ShouldBe(7u);
        command.PerformedByName.ShouldBe(expected);
    }

    [Fact(DisplayName = "A refusal should answer 409 with its message")]
    public async Task HandleAsync_ShouldSendConflict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<VerifyTinManuallyCommand>(), ct))
            .ReturnsAsync((ErrorOr<Updated>)TinProfileErrors.ConcurrentChange);
        var endpoint = Factory.Create<VerifyTinManuallyEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        endpoint.ValidationFailures.ShouldHaveSingleItem().ErrorMessage.ShouldBe(TinProfileErrors.ConcurrentChange.Description);
    }
}
