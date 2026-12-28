using Neba.Api.Features.Sponsors.GetSponsorDetail;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Sponsors.GetSponsorDetail;

[UnitTest]
[Component("Sponsors")]
public sealed class GetSponsorDetailSummaryTests
{
    [Fact(DisplayName = "Constructor should build its example without throwing")]
    public void Constructor_ShouldBuildTheExample()
    {
        // Arrange & Act
        var summary = new GetSponsorDetailEndpointSummary();

        // Assert
        summary.Responses.Keys.Order().ShouldBe([200, 404]);
    }
}
