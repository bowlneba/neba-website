using FastEndpoints;

using Neba.Api.Features.TaxReporting.ListTaxYears;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.ListTaxYears;

[UnitTest]
[Component("TaxReporting")]
public sealed class ListTaxYearsEndpointTests
{
    private static Mock<IQueryHandler<ListTaxYearsQuery, IReadOnlyCollection<TaxYearDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ListTaxYearsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the years to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ListTaxYearsQuery>(), ct))
            .ReturnsAsync(TaxYearDtoFactory.Bogus(3, 2971));
        var endpoint = Factory.Create<ListTaxYearsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ct);

        // Assert
        endpoint.Response.TotalItems.ShouldBe(3);
        await Verify(endpoint.Response);
    }
}
