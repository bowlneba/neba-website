using FastEndpoints;

using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetYearlyEarningsCounts;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetYearlyEarningsCountsEndpointTests
{
    private static Mock<IQueryHandler<GetYearlyEarningsCountsQuery, YearlyEarningsCountsDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetYearlyEarningsCountsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/earnings/counts");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the counts to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        GetYearlyEarningsCountsQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetYearlyEarningsCountsQuery>(), ct))
            .Callback<GetYearlyEarningsCountsQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(YearlyEarningsCountsDtoFactory.Bogus(1, 2974).Single());
        var endpoint = Factory.Create<GetYearlyEarningsCountsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetYearlyEarningsCountsRequestFactory.Create(year: 2026), ct);

        // Assert
        captured.ShouldBe(GetYearlyEarningsCountsQueryFactory.Create(year: 2026));
        await Verify(endpoint.Response);
    }
}
