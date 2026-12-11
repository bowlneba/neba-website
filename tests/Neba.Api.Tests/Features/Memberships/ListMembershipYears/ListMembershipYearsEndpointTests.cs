using FastEndpoints;

using Neba.Api.Features.Memberships.ListMembershipYears;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;

namespace Neba.Api.Tests.Features.Memberships.ListMembershipYears;

[UnitTest]
[Component("Memberships")]
public sealed class ListMembershipYearsEndpointTests
{
    private static Mock<IQueryHandler<ListMembershipYearsQuery, IReadOnlyCollection<MembershipYearDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Memberships.View permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ListMembershipYearsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/membership-years/");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Memberships.View"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the years to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ListMembershipYearsQuery>(), ct))
            .ReturnsAsync(MembershipYearDtoFactory.Bogus(3, 3041));
        var endpoint = Factory.Create<ListMembershipYearsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        endpoint.Response.TotalItems.ShouldBe(3);
        await Verify(endpoint.Response);
    }
}
