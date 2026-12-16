using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.CheckAllUnverifiedTins;

[UnitTest]
[Component("TaxReporting")]
public sealed class CheckAllUnverifiedTinsEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<CheckAllUnverifiedTinsCommand, int>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a POST route that needs the Tax.VerifyTin permission")]
    public void Configure_ShouldRegisterPermissionProtectedPostRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<CheckAllUnverifiedTinsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/tin-checks");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.VerifyTin"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should answer 202 with the queued count")]
    public async Task HandleAsync_ShouldReturnAccepted()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new CheckAllUnverifiedTinsCommand { Year = 2026 }, ct))
            .ReturnsAsync((ErrorOr<int>)7);
        var endpoint = Factory.Create<CheckAllUnverifiedTinsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new CheckAllUnverifiedTinsRequest { Year = 2026 }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status202Accepted);
        endpoint.Response.QueuedCount.ShouldBe(7);
    }

    [Fact(DisplayName = "HandleAsync should answer 400 with the message when the command fails")]
    public async Task HandleAsync_ShouldSendError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new CheckAllUnverifiedTinsCommand { Year = 2026 }, ct))
            .ReturnsAsync((ErrorOr<int>)Error.Failure("Tin.Failed", "The checks could not be queued."));
        var endpoint = Factory.Create<CheckAllUnverifiedTinsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new CheckAllUnverifiedTinsRequest { Year = 2026 }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        endpoint.ValidationFailures.ShouldHaveSingleItem().ErrorMessage.ShouldBe("The checks could not be queued.");
    }
}