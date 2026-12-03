using FastEndpoints;

using Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;

namespace Neba.Api.Tests.Features.BowlingCenters.ListBowlingCenterRecords;

[UnitTest]
[Component("BowlingCenters")]
public sealed class ListBowlingCenterRecordsEndpointTests
{
    private static Mock<IQueryHandler<ListBowlingCenterRecordsQuery, PagedResult<BowlingCenterRecordSummaryDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the BowlingCenters.ViewCenters permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ListBowlingCenterRecordsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/bowling-centers/records");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:BowlingCenters.ViewCenters"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the page to the response")]
    public async Task HandleAsync_ShouldMapQueryAndResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var items = BowlingCenterRecordSummaryDtoFactory.Bogus(3, 1001);
        ListBowlingCenterRecordsQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ListBowlingCenterRecordsQuery>(), ct))
            .Callback<ListBowlingCenterRecordsQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(new PagedResult<BowlingCenterRecordSummaryDto>(items, 40));
        var endpoint = Factory.Create<ListBowlingCenterRecordsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ListBowlingCenterRecordsRequestFactory.Create(search: "lanes", page: 2, pageSize: 3), ct);

        // Assert
        captured.ShouldBe(ListBowlingCenterRecordsQueryFactory.Create(search: "lanes", page: 2, pageSize: 3));
        endpoint.Response.TotalItems.ShouldBe(40);
        endpoint.Response.PageNumber.ShouldBe(2);
        endpoint.Response.PageSize.ShouldBe(3);
        await Verify(endpoint.Response);
    }
}
