using FastEndpoints;

using Neba.Api.Features.TaxReporting.GetTaxProfileCounts;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxProfileCounts;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxProfileCountsEndpointTests
{
    private static Mock<IQueryHandler<GetTaxProfileCountsQuery, int>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetTaxProfileCountsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-profiles/counts");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should return the count")]
    public async Task HandleAsync_ShouldReturnCount()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetTaxProfileCountsQuery>(), ct)).ReturnsAsync(4);
        var endpoint = Factory.Create<GetTaxProfileCountsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        endpoint.Response.DiffersFromSoftwareCount.ShouldBe(4);
    }
}
