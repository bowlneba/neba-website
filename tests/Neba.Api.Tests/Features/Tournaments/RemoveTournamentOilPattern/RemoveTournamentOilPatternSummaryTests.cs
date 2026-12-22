using Neba.Api.Features.Tournaments.RemoveTournamentOilPattern;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.RemoveTournamentOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class RemoveTournamentOilPatternSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and register every documented response")]
    public void Constructor_ShouldDescribeEndpointAndResponses()
    {
        // Arrange
        Func<RemoveTournamentOilPatternSummary> create = () => new();

        // Act
        var summary = create();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Tournaments.SetLanePattern");
        summary.Responses.Keys.ShouldBe([204, 400, 401, 403, 404, 409], ignoreOrder: true);
    }
}
