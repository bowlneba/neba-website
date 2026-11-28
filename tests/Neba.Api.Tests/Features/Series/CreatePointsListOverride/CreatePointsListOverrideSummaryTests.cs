using Neba.Api.Features.Series.CreatePointsListOverride;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.CreatePointsListOverride;

[UnitTest]
[Component("Series")]
public sealed class CreatePointsListOverrideSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint, name the permission and register its responses")]
    public void Constructor_ShouldDescribeTheEndpoint()
    {
        // Arrange & Act
        var summary = new CreatePointsListOverrideSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Series.ManageAdvancement");
        summary.Responses.Keys.Order().ShouldBe([201, 400, 401, 403, 404, 409, 422]);
    }
}
