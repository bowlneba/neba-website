using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.TaxReporting.ReturnToSoftware;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.ReturnToSoftware;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.ReturnToSoftware;

[UnitTest]
[Component("TaxReporting")]
public sealed class ReturnToSoftwareEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<ReturnToSoftwareCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    private static Mock<IAuthorizationService> Authorization(bool recentCode = true)
    {
        var authorization = new Mock<IAuthorizationService>(MockBehavior.Strict);
        authorization
            .Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object?>(), "MfaPermission:Tax.VerifyTin"))
            .ReturnsAsync(recentCode ? AuthorizationResult.Success() : AuthorizationResult.Failed());

        return authorization;
    }

    private static ReturnToSoftwareRequest Request(string reason = "Because")
        => new()
        {
            BowlerId = "01JSTX1234567890ABCDEFGHJK",
            NameOwner = new ReturnToSoftwareInput { Owner = "Software", Reason = reason, Version = 7 }
        };

    [Fact(DisplayName = "Configure should register a PUT route that needs Tax.VerifyTin")]
    public void Configure_ShouldRegisterProtectedPutRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ReturnToSoftwareEndpoint>(Handler().Object, Authorization().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/tax-profiles/{bowlerId}/name-owner");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.VerifyTin"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Theory(DisplayName = "HandleAsync should record the caller's email, or unknown")]
    [InlineData("staff@example.com", "staff@example.com", TestDisplayName = "Email claim")]
    [InlineData(null, "unknown", TestDisplayName = "No email claim")]
    public async Task HandleAsync_ShouldMapCommand(string? email, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        ReturnToSoftwareCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ReturnToSoftwareCommand>(), ct))
            .Callback((ReturnToSoftwareCommand command, CancellationToken _) => captured = command)
            .ReturnsAsync((ErrorOr<Updated>)Result.Updated);
        var endpoint = Factory.Create<ReturnToSoftwareEndpoint>(
            context => context.User = new ClaimsPrincipal(new ClaimsIdentity(email is null ? [] : [new Claim("email", email)])),
            handler.Object, Authorization().Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        var command = captured.ShouldNotBeNull();
        command.BowlerId.Value.ToString().ShouldBe("01JSTX1234567890ABCDEFGHJK");
        command.Reason.ShouldBe("Because");
        command.Version.ShouldBe(7u);
        command.PerformedByName.ShouldBe(expected);
        command.HasRecentCode.ShouldBeTrue();
    }

    [Fact(DisplayName = "A refusal should answer 409 with its message")]
    public async Task HandleAsync_ShouldSendConflict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ReturnToSoftwareCommand>(), ct))
            .ReturnsAsync((ErrorOr<Updated>)TinProfileErrors.ConcurrentChange);
        var endpoint = Factory.Create<ReturnToSoftwareEndpoint>(handler.Object, Authorization().Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        endpoint.ValidationFailures.ShouldHaveSingleItem().ErrorMessage.ShouldBe(TinProfileErrors.ConcurrentChange.Description);
    }

    [Fact(DisplayName = "A verified bowler without a recent code should be answered 403")]
    public async Task HandleAsync_ShouldSendForbidden_WhenCodeIsNeeded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.Is<ReturnToSoftwareCommand>(c => !c.HasRecentCode), ct))
            .ReturnsAsync((ErrorOr<Updated>)TinProfileErrors.RecentCodeRequired);
        var endpoint = Factory.Create<ReturnToSoftwareEndpoint>(
            context => context.RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
            handler.Object, Authorization(recentCode: false).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }
}
