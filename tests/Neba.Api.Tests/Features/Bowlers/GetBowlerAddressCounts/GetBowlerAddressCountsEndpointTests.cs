using FastEndpoints;

using Neba.Api.Features.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.GetBowlerAddressCounts;

[UnitTest]
[Component("Bowlers")]
public sealed class GetBowlerAddressCountsEndpointTests
{
    private static Mock<IQueryHandler<GetBowlerAddressCountsQuery, BowlerAddressCountsDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Bowlers.ViewAddresses permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetBowlerAddressCountsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/bowlers/addresses/counts");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Bowlers.ViewAddresses"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the counts to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new GetBowlerAddressCountsQuery(), ct))
            .ReturnsAsync(BowlerAddressCountsDtoFactory.Create());
        var endpoint = Factory.Create<GetBowlerAddressCountsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        await Verify(endpoint.Response);
    }
}
