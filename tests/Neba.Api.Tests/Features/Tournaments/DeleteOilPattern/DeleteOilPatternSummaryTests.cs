using Neba.Api.Features.Tournaments.DeleteOilPattern;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.DeleteOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class DeleteOilPatternSummaryTests
{
    [Fact(DisplayName = "Summary should name the permission and document every response")]
    public void Constructor_ShouldDocumentPermissionAndResponses()
    {
        // Arrange

        // Act
        var summary = new DeleteOilPatternSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("OilPatterns.Delete");
        summary.Responses.Keys.ShouldBe([204, 400, 401, 403, 409], ignoreOrder: true);
    }
}
