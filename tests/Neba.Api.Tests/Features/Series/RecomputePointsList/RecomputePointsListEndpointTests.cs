using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.RecomputePointsList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Series.RecomputePointsList;

[UnitTest]
[Component("Series")]
public sealed class RecomputePointsListEndpointTests
{
    private static Mock<NebaMessaging.ICommandHandler<RecomputePointsListCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a POST route at /series/{id}/points-list/recomputations that needs the Series.EditSeries permission")]
    public void Configure_ShouldRegisterPermissionProtectedRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<RecomputePointsListEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain("/series/{id}/points-list/recomputations");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Series.EditSeries"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and return 204")]
    public async Task HandleAsync_ShouldMapRequestToCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = RecomputePointsListRequestFactory.Bogus(1, 412).Single();
        RecomputePointsListCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<RecomputePointsListCommand>(), ct))
            .Callback<RecomputePointsListCommand, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<RecomputePointsListEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        captured.ShouldNotBeNull();
        captured.SeriesId.ShouldBe(new SeriesId(request.Id));
        captured.Version.ShouldBe(request.Recomputation.Version);
        captured.ConfirmResetOfficial.ShouldBe(request.Recomputation.ConfirmResetOfficial);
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
        handler.Setup(h => h.HandleAsync(It.IsAny<RecomputePointsListCommand>(), ct)).ReturnsAsync(error);
        var endpoint = Factory.Create<RecomputePointsListEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(RecomputePointsListRequestFactory.Bogus(1, 412).Single(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}