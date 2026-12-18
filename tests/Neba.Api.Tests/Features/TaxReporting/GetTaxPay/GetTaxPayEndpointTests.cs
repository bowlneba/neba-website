using FastEndpoints;

using Neba.Api.Features.TaxReporting.GetTaxPay;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxPay;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxPayEndpointTests
{
    private static Mock<IQueryHandler<GetTaxPayQuery, TaxPayDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange

        // Act
        var endpoint = Factory.Create<GetTaxPayEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/pay");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the year to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        GetTaxPayQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetTaxPayQuery>(), ct))
            .Callback<GetTaxPayQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(TaxPayDtoFactory.Bogus(1, 7101).Single());
        var endpoint = Factory.Create<GetTaxPayEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetTaxPayRequestFactory.Create(year: 2026), ct);

        // Assert
        captured.ShouldBe(GetTaxPayQueryFactory.Create(year: 2026));
        await Verify(endpoint.Response);
    }
}
