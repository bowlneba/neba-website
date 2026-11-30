using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.CreatePointsListOverride;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Series.CreatePointsListOverride;

[UnitTest]
[Component("Series")]
public sealed class CreatePointsListOverrideEndpointTests
{
    private static Action<Microsoft.AspNetCore.Http.HttpContext> AsCaller(Ulid? callerId = null)
        => ctx => ctx.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(JwtRegisteredClaimNames.Sub, (callerId ?? Ulid.NewUlid()).ToString())], "test"));

    private static Mock<NebaMessaging.ICommandHandler<CreatePointsListOverrideCommand, CreatedPointsListOverride>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a POST route at /series/{id}/points-list/overrides that needs the Series.ManageAdvancement permission")]
    public void Configure_ShouldRegisterPermissionProtectedPostRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<CreatePointsListOverrideEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain("/series/{id}/points-list/overrides");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Series.ManageAdvancement"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should return 401 and call no handler when the caller has no user id")]
    public async Task HandleAsync_ShouldReturn401_WhenNoCaller()
    {
        // Arrange
        var handler = Handler();
        var endpoint = Factory.Create<CreatePointsListOverrideEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(CreatePointsListOverrideRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(401);
        handler.VerifyNoOtherCalls();
    }

    // Send.CreatedAtAsync needs a LinkGenerator that Factory.Create does not provide, so the call throws once the
    // command is dispatched. The 201 body is covered by SeriesAdvancementWriteEndpointsTests over real HTTP.
    [Fact(DisplayName = "HandleAsync should map the request and caller to the command and reach the 201 branch")]
    public async Task HandleAsync_ShouldMapCommandAndTakeCreatedBranch_WhenOverrideIsSaved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var caller = Ulid.Parse("01M7XPMPJMC55SRJYQBHJPK7M8", CultureInfo.InvariantCulture);
        var request = CreatePointsListOverrideRequestFactory.Bogus(1, 414).Single();
        CreatePointsListOverrideCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<CreatePointsListOverrideCommand>(), ct))
            .Callback<CreatePointsListOverrideCommand, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(new CreatedPointsListOverride(PointsListOverrideId.New(), 4));
        var endpoint = Factory.Create<CreatePointsListOverrideEndpoint>(AsCaller(caller), handler.Object);

        // Act
        Task Act() => endpoint.HandleAsync(request, ct);

        // Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(Act);
        exception.Message.ShouldContain("LinkGenerator");
        captured.ShouldNotBeNull();
        captured.SeriesId.ShouldBe(new SeriesId(request.Id));
        captured.BowlerId.ShouldBe(new BowlerId(request.PointsListOverride.BowlerId));
        captured.Kind.Value.ShouldBe(request.PointsListOverride.Kind);
        captured.Points.ShouldBe(request.PointsListOverride.Points);
        captured.CallerUserId.ShouldBe(caller);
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
        handler.Setup(h => h.HandleAsync(It.IsAny<CreatePointsListOverrideCommand>(), ct)).ReturnsAsync(error);
        var endpoint = Factory.Create<CreatePointsListOverrideEndpoint>(AsCaller(), handler.Object);

        // Act
        await endpoint.HandleAsync(CreatePointsListOverrideRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}