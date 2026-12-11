using FastEndpoints;

using Neba.Api.Features.Memberships.GetFirstSeasonCounts;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;

namespace Neba.Api.Tests.Features.Memberships.GetFirstSeasonCounts;

[UnitTest]
[Component("Memberships")]
public sealed class GetFirstSeasonCountsEndpointTests
{
    private static Mock<IQueryHandler<GetFirstSeasonCountsQuery, FirstSeasonCountsDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Memberships.View permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetFirstSeasonCountsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/membership-years/{year}/first-season-counts");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Memberships.View"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should pass the year and map the counts")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.Is<GetFirstSeasonCountsQuery>(query => query.Year == 2026), ct))
            .ReturnsAsync(FirstSeasonCountsDtoFactory.Bogus(1, 3044).Single());
        var endpoint = Factory.Create<GetFirstSeasonCountsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetFirstSeasonCountsRequest { Year = 2026 }, ct);

        // Assert
        await Verify(endpoint.Response);
    }
}
