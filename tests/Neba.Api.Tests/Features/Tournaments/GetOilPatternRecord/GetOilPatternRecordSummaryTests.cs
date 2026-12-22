using Neba.Api.Features.Tournaments.GetOilPatternRecord;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.GetOilPatternRecord;

[UnitTest]
[Component("Tournaments")]
public sealed class GetOilPatternRecordSummaryTests
{
    [Fact(DisplayName = "Summary should name the permission and document every response")]
    public void Constructor_ShouldDocumentPermissionAndResponses()
    {
        // Arrange

        // Act
        var summary = new GetOilPatternRecordSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("OilPatterns.View");
        summary.Responses.Keys.ShouldBe([200, 400, 401, 403, 404], ignoreOrder: true);
    }
}
