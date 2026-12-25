using Neba.Api.Features.Tournaments.ListSideCuts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListSideCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class ListSideCutsSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and register every documented response")]
    public void Constructor_ShouldDescribeEndpointAndResponses()
    {
        // Arrange
        static ListSideCutsSummary Create() => new();

        // Act
        var summary = Create();

        // Assert
        summary.Description.ShouldContain("Tournaments.SetSideCuts");
        summary.Responses.Keys.ShouldBe([200, 401, 403], ignoreOrder: true);
    }
}
