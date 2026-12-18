using FastEndpoints;

using Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxPayEntryCount;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxPayEntryCountEndpointTests
{
    private static Mock<IQueryHandler<GetTaxPayEntryCountQuery, TaxPayEntryCountDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange

        // Act
        var endpoint = Factory.Create<GetTaxPayEntryCountEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/pay/entry-count");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the year to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        GetTaxPayEntryCountQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetTaxPayEntryCountQuery>(), ct))
            .Callback<GetTaxPayEntryCountQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(TaxPayEntryCountDtoFactory.Bogus(1, 7102).Single());
        var endpoint = Factory.Create<GetTaxPayEntryCountEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetTaxPayEntryCountRequestFactory.Create(year: 2026), ct);

        // Assert
        captured.ShouldBe(GetTaxPayEntryCountQueryFactory.Create(year: 2026));
        await Verify(endpoint.Response);
    }
}
