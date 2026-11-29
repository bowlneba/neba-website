using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.SetFinaleOrder;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Series.SetFinaleOrder;

[UnitTest]
[Component("Series")]
public sealed class SetFinaleOrderEndpointTests
{
    private static Mock<NebaMessaging.ICommandHandler<SetFinaleOrderCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route at /series/{id}/finale/finishing-order that needs the Series.ManageFinale permission")]
    public void Configure_ShouldRegisterPermissionProtectedRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<SetFinaleOrderEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/series/{id}/finale/finishing-order");
        endpoint.Definition.PreBuiltUserPolicies!.ShouldBe(["Permission:Series.ManageFinale"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and return 204")]
    public async Task HandleAsync_ShouldMapRequestToCommand_AndReturn204()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = SetFinaleOrderRequestFactory.Bogus(1, 1101).Single();
        SetFinaleOrderCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<SetFinaleOrderCommand>(), ct))
            .Callback<SetFinaleOrderCommand, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<SetFinaleOrderEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        captured.ShouldNotBeNull();
        captured.SeriesId.ShouldBe(new SeriesId(request.Id));
        captured.Version.ShouldBe(request.FinishingOrder.Version);
        captured.BowlerIds.ShouldBe(request.FinishingOrder.BowlerIds.Select(id => new BowlerId(id)));
        captured.ConfirmChangeOfficial.ShouldBe(request.FinishingOrder.ConfirmChangeOfficial);
    }

    [Theory(DisplayName = "HandleAsync should map NotFound, Conflict and Validation errors to 404, 409 and 422")]
    [InlineData("NotFound", 404, TestDisplayName = "type NotFound, expected 404")]
    [InlineData("Conflict", 409, TestDisplayName = "type Conflict, expected 409")]
    [InlineData("Validation", 422, TestDisplayName = "type Validation, expected 422")]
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
        handler.Setup(h => h.HandleAsync(It.IsAny<SetFinaleOrderCommand>(), ct)).ReturnsAsync(error);
        var endpoint = Factory.Create<SetFinaleOrderEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SetFinaleOrderRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}