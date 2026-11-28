using Neba.Api.Features.Series.MakePointsListOfficial;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.MakePointsListOfficial;

[UnitTest]
[Component("Series")]
public sealed class MakePointsListOfficialSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint, name the permission and register its responses")]
    public void Constructor_ShouldDescribeTheEndpoint()
    {
        // Arrange & Act
        var summary = new MakePointsListOfficialSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Series.MakeStageOfficial");
        summary.Responses.Keys.Order().ShouldBe([204, 400, 401, 403, 404, 409]);
    }
}
