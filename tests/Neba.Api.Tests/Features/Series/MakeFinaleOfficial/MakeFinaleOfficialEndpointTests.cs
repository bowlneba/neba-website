using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.MakeFinaleOfficial;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Series.MakeFinaleOfficial;

[UnitTest]
[Component("Series")]
public sealed class MakeFinaleOfficialEndpointTests
{
    private static Mock<NebaMessaging.ICommandHandler<MakeFinaleOfficialCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route at /series/{id}/finale/official that needs the Series.MakeStageOfficial permission")]
    public void Configure_ShouldRegisterPermissionProtectedRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<MakeFinaleOfficialEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/series/{id}/finale/official");
        endpoint.Definition.PreBuiltUserPolicies!.ShouldBe(["Permission:Series.MakeStageOfficial"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and return 204")]
    public async Task HandleAsync_ShouldMapRequestToCommand_AndReturn204()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = MakeFinaleOfficialRequestFactory.Bogus(1, 1201).Single();
        MakeFinaleOfficialCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<MakeFinaleOfficialCommand>(), ct))
            .Callback<MakeFinaleOfficialCommand, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<MakeFinaleOfficialEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        captured.ShouldNotBeNull();
        captured.SeriesId.ShouldBe(new SeriesId(request.Id));
        captured.Version.ShouldBe(request.Official.Version);
        captured.Amounts.ShouldBeEmpty();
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
        handler.Setup(h => h.HandleAsync(It.IsAny<MakeFinaleOfficialCommand>(), ct)).ReturnsAsync(error);
        var endpoint = Factory.Create<MakeFinaleOfficialEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(MakeFinaleOfficialRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }

    [Fact(DisplayName = "HandleAsync should map the amounts and permissions, and return 403 when they are not allowed")]
    public async Task HandleAsync_ShouldReturn403_WhenAmountsAreNotAllowed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = MakeFinaleOfficialRequestFactory.Create(
            official: MakeFinaleOfficialInputFactory.Create(amounts: [SeriesPayoutAmountInputFactory.Create(1, 175m)]));
        MakeFinaleOfficialCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<MakeFinaleOfficialCommand>(), ct))
            .Callback<MakeFinaleOfficialCommand, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(SeriesPayoutErrors.AmountsNotAllowed);
        var endpoint = Factory.Create<MakeFinaleOfficialEndpoint>(handler.Object);
        endpoint.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(Permissions.ClaimType, Permissions.MakeStageOfficial.Value)]));

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(403);
        captured.ShouldNotBeNull();
        captured.Amounts.Select(a => (a.Position, a.Amount)).ShouldBe([(1, 175m)]);
        captured.CallerPermissions.ShouldBe([Permissions.MakeStageOfficial.Value]);
    }
}