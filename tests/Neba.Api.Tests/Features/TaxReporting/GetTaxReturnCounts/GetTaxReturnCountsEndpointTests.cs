using FastEndpoints;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxReturnCounts;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxReturnCounts;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxReturnCountsEndpointTests
{
    private static Mock<IQueryHandler<GetTaxReturnCountsQuery, TaxReturnCountsDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetTaxReturnCountsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/forms/{form}/returns/counts");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should return the counts")]
    public async Task HandleAsync_ShouldReturnCounts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new GetTaxReturnCountsQuery(TaxForm.Misc1099, 2026), ct))
            .ReturnsAsync(new TaxReturnCountsDto(1, 2, 3));
        var endpoint = Factory.Create<GetTaxReturnCountsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetTaxReturnCountsRequest { Year = 2026, Form = "1099-misc" }, ct);

        // Assert
        endpoint.Response.RejectedCount.ShouldBe(1);
        endpoint.Response.ErrorCount.ShouldBe(2);
        endpoint.Response.ChangedCount.ShouldBe(3);
    }
}
