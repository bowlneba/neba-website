using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.TaxReporting.ChangeLegalName;
using Neba.Api.Features.TaxReporting.ChangeLegalName;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.ChangeLegalName;

[UnitTest]
[Component("TaxReporting")]
public sealed class ChangeLegalNameEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<ChangeLegalNameCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    private static Mock<IAuthorizationService> Authorization(bool recentCode = true)
    {
        var authorization = new Mock<IAuthorizationService>(MockBehavior.Strict);
        authorization
            .Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object?>(), "MfaPermission:Tax.VerifyTin"))
            .ReturnsAsync(recentCode ? AuthorizationResult.Success() : AuthorizationResult.Failed());

        return authorization;
    }

    private static ChangeLegalNameRequest Request(string reason = "Because")
        => new()
        {
            BowlerId = "01JSTX1234567890ABCDEFGHJK",
            LegalName = new ChangeLegalNameInput { FirstName = "Pat", MiddleName = "Q", LastName = "Sample", Suffix = "Jr.", Nickname = "Patty", Reason = reason, Version = 7 }
        };

    [Fact(DisplayName = "Configure should register a PUT route that needs Tax.VerifyTin")]
    public void Configure_ShouldRegisterProtectedPutRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ChangeLegalNameEndpoint>(Handler().Object, Authorization().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/tax-profiles/{bowlerId}/legal-name");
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
        ChangeLegalNameCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ChangeLegalNameCommand>(), ct))
            .Callback((ChangeLegalNameCommand command, CancellationToken _) => captured = command)
            .ReturnsAsync((ErrorOr<Updated>)Result.Updated);
        var endpoint = Factory.Create<ChangeLegalNameEndpoint>(
            context => context.User = new ClaimsPrincipal(new ClaimsIdentity(email is null ? [] : [new Claim("email", email)])),
            handler.Object, Authorization().Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        var command = captured.ShouldNotBeNull();
        command.BowlerId.Value.ToString().ShouldBe("01JSTX1234567890ABCDEFGHJK");
        command.FirstName.ShouldBe("Pat");
        command.MiddleName.ShouldBe("Q");
        command.Nickname.ShouldBe("Patty");
        command.LastName.ShouldBe("Sample");
        command.Suffix.ShouldBe(Neba.Api.Features.Bowlers.Domain.NameSuffix.Jr);
        command.Reason.ShouldBe("Because");
        command.Version.ShouldBe(7u);
        command.PerformedByName.ShouldBe(expected);
        command.HasRecentCode.ShouldBeTrue();
    }

    [Fact(DisplayName = "An input refusal should answer 422 with its message")]
    public async Task HandleAsync_ShouldSendUnprocessable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ChangeLegalNameCommand>(), ct))
            .ReturnsAsync((ErrorOr<Updated>)TinProfileErrors.NameUnchanged);
        var endpoint = Factory.Create<ChangeLegalNameEndpoint>(handler.Object, Authorization().Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        endpoint.ValidationFailures.ShouldHaveSingleItem().ErrorMessage
            .ShouldBe(TinProfileErrors.NameUnchanged.Description);
    }

    [Fact(DisplayName = "A refusal should answer 409 with its message")]
    public async Task HandleAsync_ShouldSendConflict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ChangeLegalNameCommand>(), ct))
            .ReturnsAsync((ErrorOr<Updated>)TinProfileErrors.ConcurrentChange);
        var endpoint = Factory.Create<ChangeLegalNameEndpoint>(handler.Object, Authorization().Object);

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
        handler.Setup(h => h.HandleAsync(It.Is<ChangeLegalNameCommand>(c => !c.HasRecentCode), ct))
            .ReturnsAsync((ErrorOr<Updated>)TinProfileErrors.RecentCodeRequired);
        var endpoint = Factory.Create<ChangeLegalNameEndpoint>(
            context => context.RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
            handler.Object, Authorization(recentCode: false).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }
}
