using Neba.Api.Features.Tournaments.GetTournamentSideCuts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.GetTournamentSideCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class GetTournamentSideCutsSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and register every documented response")]
    public void Constructor_ShouldDescribeEndpointAndResponses()
    {
        // Arrange
        static GetTournamentSideCutsSummary Create() => new();

        // Act
        var summary = Create();

        // Assert
        summary.Description.ShouldContain("Tournaments.SetSideCuts");
        summary.Responses.Keys.ShouldBe([200, 400, 401, 403, 404], ignoreOrder: true);
    }
}
