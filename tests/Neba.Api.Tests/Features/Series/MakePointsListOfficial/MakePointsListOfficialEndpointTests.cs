using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.MakePointsListOfficial;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Series.MakePointsListOfficial;

[UnitTest]
[Component("Series")]
public sealed class MakePointsListOfficialEndpointTests
{
    private static Mock<NebaMessaging.ICommandHandler<MakePointsListOfficialCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route at /series/{id}/points-list/official that needs the Series.MakeStageOfficial permission")]
    public void Configure_ShouldRegisterPermissionProtectedRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<MakePointsListOfficialEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/series/{id}/points-list/official");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Series.MakeStageOfficial"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and return 204")]
    public async Task HandleAsync_ShouldMapRequestToCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = MakePointsListOfficialRequestFactory.Bogus(1, 411).Single();
        MakePointsListOfficialCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<MakePointsListOfficialCommand>(), ct))
            .Callback<MakePointsListOfficialCommand, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<MakePointsListOfficialEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        captured.ShouldNotBeNull();
        captured.SeriesId.ShouldBe(new SeriesId(request.Id));
        captured.Version.ShouldBe(request.Official.Version);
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
        handler.Setup(h => h.HandleAsync(It.IsAny<MakePointsListOfficialCommand>(), ct)).ReturnsAsync(error);
        var endpoint = Factory.Create<MakePointsListOfficialEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(MakePointsListOfficialRequestFactory.Bogus(1, 411).Single(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}