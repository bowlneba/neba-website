using FastEndpoints;

using Neba.Api.Features.Memberships.ListNonRenewals;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;

namespace Neba.Api.Tests.Features.Memberships.ListNonRenewals;

[UnitTest]
[Component("Memberships")]
public sealed class ListNonRenewalsEndpointTests
{
    private static Mock<IQueryHandler<ListNonRenewalsQuery, PagedResult<NonRenewalDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Memberships.View permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ListNonRenewalsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/membership-years/{year}/non-renewals");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Memberships.View"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should pass the year and page and map the bowlers")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(
                It.Is<ListNonRenewalsQuery>(query => query.Year == 2026 && query.Page == 2 && query.PageSize == 3), ct))
            .ReturnsAsync(new PagedResult<NonRenewalDto>(NonRenewalDtoFactory.Bogus(3, 3043), 6));
        var endpoint = Factory.Create<ListNonRenewalsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new ListNonRenewalsRequest { Year = 2026, Page = 2, PageSize = 3 }, ct);

        // Assert
        await Verify(endpoint.Response);
    }
}
