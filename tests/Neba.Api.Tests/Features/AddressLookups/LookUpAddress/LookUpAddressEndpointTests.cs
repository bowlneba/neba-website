using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.Api.Geography;
using Neba.Api.Messaging;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.AddressLookups.LookUpAddress;

[UnitTest]
[Component("AddressLookups")]
public sealed class LookUpAddressEndpointTests
{
    private static Mock<IQueryHandler<LookUpAddressQuery, ErrorOr<AddressLookupDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a POST route that needs either address verify permission")]
    public void Configure_ShouldRegisterPolicyProtectedPostRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<LookUpAddressEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldHaveSingleItem().TrimEnd('/').ShouldBe("/address-lookups");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["CanLookUpAddresses"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query, echo the unit and map the matches")]
    public async Task HandleAsync_ShouldMapQueryAndResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var matches = AddressLookupMatchDtoFactory.Bogus(3, 1101);
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(LookUpAddressQueryFactory.Create(), ct))
            .ReturnsAsync(AddressLookupDtoFactory.Create(matches));
        var endpoint = Factory.Create<LookUpAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(LookUpAddressRequestFactory.Create(unit: "2B"), ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should answer 200 with isAvailable false when the map service cannot answer")]
    public async Task HandleAsync_ShouldReturnUnavailable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(LookUpAddressQueryFactory.Create(), ct))
            .ReturnsAsync(GeocodingErrors.NotAvailable);
        var endpoint = Factory.Create<LookUpAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(LookUpAddressRequestFactory.Create(unit: "2B"), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        endpoint.Response.IsAvailable.ShouldBeFalse();
        endpoint.Response.Unit.ShouldBe("2B");
        endpoint.Response.Matches.ShouldBeEmpty();
    }
}
