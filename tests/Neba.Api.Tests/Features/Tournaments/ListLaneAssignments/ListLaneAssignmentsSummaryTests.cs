using Neba.Api.Features.Tournaments.ListLaneAssignments;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListLaneAssignments;

[UnitTest]
[Component("Tournaments")]
public sealed class ListLaneAssignmentsSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new ListLaneAssignmentsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "Constructor should set an example request")]
    public void Constructor_ShouldSetExampleRequest_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new ListLaneAssignmentsSummary();

        // Assert
        summary.ExampleRequest.ShouldBeOfType<ListLaneAssignmentsRequest>();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(404, TestDisplayName = "404")]
    [InlineData(429, TestDisplayName = "429")]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange

        // Act
        var summary = new ListLaneAssignmentsSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}