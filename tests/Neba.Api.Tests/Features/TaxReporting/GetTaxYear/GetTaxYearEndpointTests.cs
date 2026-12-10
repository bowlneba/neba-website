using FastEndpoints;

using Neba.Api.Features.TaxReporting.GetTaxYear;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxYear;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxYearEndpointTests
{
    private static Mock<IQueryHandler<GetTaxYearQuery, TaxYearDetailDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetTaxYearEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the year to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        GetTaxYearQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetTaxYearQuery>(), ct))
            .Callback<GetTaxYearQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(TaxYearDetailDtoFactory.Bogus(1, 2972).Single());
        var endpoint = Factory.Create<GetTaxYearEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetTaxYearRequestFactory.Create(year: 2026), ct);

        // Assert
        captured.ShouldBe(GetTaxYearQueryFactory.Create(year: 2026));
        await Verify(endpoint.Response);
    }
}
