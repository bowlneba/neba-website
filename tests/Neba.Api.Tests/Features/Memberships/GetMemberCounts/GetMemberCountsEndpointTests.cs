using FastEndpoints;

using Neba.Api.Features.Memberships.GetMemberCounts;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;

namespace Neba.Api.Tests.Features.Memberships.GetMemberCounts;

[UnitTest]
[Component("Memberships")]
public sealed class GetMemberCountsEndpointTests
{
    private static Mock<IQueryHandler<GetMemberCountsQuery, MemberCountsDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Memberships.View permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetMemberCountsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/membership-years/{year}/member-counts");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Memberships.View"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should pass the year and excluded types and map the counts")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(
                It.Is<GetMemberCountsQuery>(query => query.Year == 2026 && query.ExcludedTypes.Single() == "NEW"), ct))
            .ReturnsAsync(MemberCountsDtoFactory.Bogus(1, 3042).Single());
        var endpoint = Factory.Create<GetMemberCountsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetMemberCountsRequest { Year = 2026, ExcludeType = ["NEW"] }, ct);

        // Assert
        await Verify(endpoint.Response);
    }
}
