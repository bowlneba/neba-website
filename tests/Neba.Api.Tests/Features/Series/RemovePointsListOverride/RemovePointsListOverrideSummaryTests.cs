using Neba.Api.Features.Series.RemovePointsListOverride;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.RemovePointsListOverride;

[UnitTest]
[Component("Series")]
public sealed class RemovePointsListOverrideSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint, name the permission and register its responses")]
    public void Constructor_ShouldDescribeTheEndpoint()
    {
        // Arrange & Act
        var summary = new RemovePointsListOverrideSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Series.ManageAdvancement");
        summary.Responses.Keys.Order().ShouldBe([204, 400, 401, 403, 404, 409]);
    }
}
