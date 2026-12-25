using Neba.Api.Features.Tournaments.SetTournamentSideCuts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.SetTournamentSideCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class SetTournamentSideCutsSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and register every documented response")]
    public void Constructor_ShouldDescribeEndpointAndResponses()
    {
        // Arrange
        static SetTournamentSideCutsSummary Create() => new();

        // Act
        var summary = Create();

        // Assert
        summary.Description.ShouldContain("Tournaments.SetSideCuts");
        summary.Responses.Keys.ShouldBe([204, 400, 401, 403, 404, 409, 422], ignoreOrder: true);
    }
}
