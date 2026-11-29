using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.RemovePointsListOverride;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Series.RemovePointsListOverride;

[UnitTest]
[Component("Series")]
public sealed class RemovePointsListOverrideEndpointTests
{
    private static Mock<NebaMessaging.ICommandHandler<RemovePointsListOverrideCommand, Deleted>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a DELETE route at /series/{id}/points-list/overrides/{overrideId} that needs the Series.ManageAdvancement permission")]
    public void Configure_ShouldRegisterPermissionProtectedRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<RemovePointsListOverrideEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("DELETE");
        endpoint.Definition.Routes.ShouldContain("/series/{id}/points-list/overrides/{overrideId}");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Series.ManageAdvancement"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and return 204")]
    public async Task HandleAsync_ShouldMapRequestToCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = RemovePointsListOverrideRequestFactory.Bogus(1, 413).Single();
        RemovePointsListOverrideCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<RemovePointsListOverrideCommand>(), ct))
            .Callback<RemovePointsListOverrideCommand, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(Result.Deleted);
        var endpoint = Factory.Create<RemovePointsListOverrideEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        captured.ShouldNotBeNull();
        captured.SeriesId.ShouldBe(new SeriesId(request.Id));
        captured.OverrideId.ShouldBe(new StageOverrideId(request.OverrideId));
        captured.Version.ShouldBe(request.Version!.Value);
        await Verify(captured);
    }

    [Theory(DisplayName = "HandleAsync should map NotFound, Conflict and Validation errors to 404, 409 and 422")]
    [InlineData("NotFound", 404, TestDisplayName = "NotFound is 404")]
    [InlineData("Conflict", 409, TestDisplayName = "Conflict is 409")]
    [InlineData("Validation", 422, TestDisplayName = "Validation is 422")]
    public async Task HandleAsync_ShouldMapErrorTypesToStatusCodes(string type, int expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var error = type switch
        {
            "NotFound" => Error.NotFound("Series.NotFound", "Not found."),
            "Conflict" => Error.Conflict("Series.Conflict", "Conflict."),
            _ => Error.Validation("Series.Validation", "Invalid."),
        };
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<RemovePointsListOverrideCommand>(), ct)).ReturnsAsync(error);
        var endpoint = Factory.Create<RemovePointsListOverrideEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(RemovePointsListOverrideRequestFactory.Bogus(1, 413).Single(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}