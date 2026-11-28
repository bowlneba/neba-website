using Neba.Api.Features.Series.RecomputePointsList;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.RecomputePointsList;

[UnitTest]
[Component("Series")]
public sealed class RecomputePointsListSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint, name the permission and register its responses")]
    public void Constructor_ShouldDescribeTheEndpoint()
    {
        // Arrange & Act
        var summary = new RecomputePointsListSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Series.EditSeries");
        summary.Responses.Keys.Order().ShouldBe([204, 400, 401, 403, 404, 409, 422]);
    }
}
