using FastEndpoints;

using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.ListBowlerAddresses;

[UnitTest]
[Component("Bowlers")]
public sealed class ListBowlerAddressesEndpointTests
{
    private static Mock<IQueryHandler<ListBowlerAddressesQuery, PagedResult<BowlerAddressListItemDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Bowlers.ViewAddresses permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ListBowlerAddressesEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/bowlers/addresses");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Bowlers.ViewAddresses"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the page to the response")]
    public async Task HandleAsync_ShouldMapQueryAndResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var items = BowlerAddressListItemDtoFactory.Bogus(3, 901);
        ListBowlerAddressesQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ListBowlerAddressesQuery>(), ct))
            .Callback<ListBowlerAddressesQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(new PagedResult<BowlerAddressListItemDto>(items, 40));
        var endpoint = Factory.Create<ListBowlerAddressesEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(
            ListBowlerAddressesRequestFactory.Create(filter: BowlerAddressFilter.NotSent, search: "pell", page: 2, pageSize: 3), ct);

        // Assert
        captured.ShouldBe(ListBowlerAddressesQueryFactory.Create(
            filter: BowlerAddressFilter.NotSent, search: "pell", page: 2, pageSize: 3));
        endpoint.Response.TotalItems.ShouldBe(40);
        endpoint.Response.PageNumber.ShouldBe(2);
        endpoint.Response.PageSize.ShouldBe(3);
        await Verify(endpoint.Response);
    }
}
