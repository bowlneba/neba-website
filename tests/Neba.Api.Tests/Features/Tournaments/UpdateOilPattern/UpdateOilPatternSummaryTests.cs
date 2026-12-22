using Neba.Api.Features.Tournaments.UpdateOilPattern;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.UpdateOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class UpdateOilPatternSummaryTests
{
    [Fact(DisplayName = "Summary should name the permission and document every response")]
    public void Constructor_ShouldDocumentPermissionAndResponses()
    {
        // Arrange

        // Act
        var summary = new UpdateOilPatternSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("OilPatterns.Edit");
        summary.Responses.Keys.ShouldBe([200, 400, 401, 403, 404, 409, 422], ignoreOrder: true);
    }
}
