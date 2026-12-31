using Neba.Api.Features.Tournaments.SetLineageAmounts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.SetLineageAmounts;

[UnitTest]
[Component("Tournaments")]
public sealed class SetLineageAmountsSummaryTests
{
    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(204)]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(409)]
    [InlineData(422)]
    [InlineData(500)]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange
        // Act
        var summary = new SetLineageAmountsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
