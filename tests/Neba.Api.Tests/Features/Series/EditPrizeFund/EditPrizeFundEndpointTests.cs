using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.EditPrizeFund;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Series.EditPrizeFund;

[UnitTest]
[Component("Series")]
public sealed class EditPrizeFundEndpointTests
{
    private static Mock<NebaMessaging.ICommandHandler<EditPrizeFundCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route at /series/{id}/prize-fund that needs the Series.ManagePayouts permission")]
    public void Configure_ShouldRegisterPermissionProtectedPutRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<EditPrizeFundEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/series/{id}/prize-fund");
        endpoint.Definition.PreBuiltUserPolicies!.ShouldBe(["Permission:Series.ManagePayouts"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and return 204")]
    public async Task HandleAsync_ShouldMapRequestToCommand_AndReturn204()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = EditPrizeFundRequestFactory.Bogus(1, 501).Single();
        EditPrizeFundCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<EditPrizeFundCommand>(), ct))
            .Callback<EditPrizeFundCommand, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<EditPrizeFundEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        captured.ShouldNotBeNull();
        captured.SeriesId.ShouldBe(new SeriesId(request.Id));
        captured.Version.ShouldBe(request.PrizeFund.Version);
        captured.Amounts.Select(a => (a.Position, a.Amount))
            .ShouldBe(request.PrizeFund.Amounts.Select(a => (a.Position, a.Amount)));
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
        handler.Setup(h => h.HandleAsync(It.IsAny<EditPrizeFundCommand>(), ct)).ReturnsAsync(error);
        var endpoint = Factory.Create<EditPrizeFundEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(EditPrizeFundRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}