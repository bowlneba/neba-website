using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.GetBowlerAddress;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.GetBowlerAddress;

[UnitTest]
[Component("Bowlers")]
public sealed class GetBowlerAddressEndpointTests
{
    private static Mock<IQueryHandler<GetBowlerAddressQuery, ErrorOr<BowlerAddressDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Bowlers.ViewAddresses permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetBowlerAddressEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/bowlers/{bowlerId}/address");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Bowlers.ViewAddresses"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should ask for the bowler and map the address to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = BowlerAddressDtoFactory.Bogus(1, 902).Single();
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new GetBowlerAddressQuery { BowlerId = dto.Id }, ct))
            .ReturnsAsync(dto);
        var endpoint = Factory.Create<GetBowlerAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetBowlerAddressRequest { BowlerId = dto.Id.Value.ToString() }, ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should answer 404 when the bowler is not found")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = BowlerId.New();
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new GetBowlerAddressQuery { BowlerId = id }, ct))
            .ReturnsAsync(BowlerErrors.NotFound(id));
        var endpoint = Factory.Create<GetBowlerAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetBowlerAddressRequest { BowlerId = id.Value.ToString() }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }
}
