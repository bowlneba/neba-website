using FastEndpoints;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.ListYearlyEarnings;

[UnitTest]
[Component("TaxReporting")]
public sealed class ListYearlyEarningsEndpointTests
{
    private static Mock<IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ListYearlyEarningsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/earnings");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the page, names and left-out reasons to the response")]
    public async Task HandleAsync_ShouldMapQueryAndResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var items = YearlyEarningsListItemDtoFactory.Bogus(3, 2973)
            .Select((item, index) => item with { IsEighteenOrUnder = index == 0 })
            .ToList();
        ListYearlyEarningsQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ListYearlyEarningsQuery>(), ct))
            .Callback<ListYearlyEarningsQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(new PagedResult<YearlyEarningsListItemDto>(items, 40));
        var endpoint = Factory.Create<ListYearlyEarningsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(
            ListYearlyEarningsRequestFactory.Create(year: 2026, filter: YearlyEarningsFilter.AtOrOverNoSsn, page: 2, pageSize: 3), ct);

        // Assert
        captured.ShouldBe(ListYearlyEarningsQueryFactory.Create(
            year: 2026, filter: YearlyEarningsFilter.AtOrOverNoSsn, page: 2, pageSize: 3));
        endpoint.Response.TotalItems.ShouldBe(40);
        endpoint.Response.PageNumber.ShouldBe(2);
        endpoint.Response.PageSize.ShouldBe(3);
        await Verify(endpoint.Response);
    }
}