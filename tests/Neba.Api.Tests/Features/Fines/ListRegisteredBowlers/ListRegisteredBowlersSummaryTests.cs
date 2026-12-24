using Neba.Api.Features.Fines.ListRegisteredBowlers;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Fines.ListRegisteredBowlers;

[UnitTest]
[Component("Fines")]
public sealed class ListRegisteredBowlersSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new ListRegisteredBowlersSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(404, TestDisplayName = "404")]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange

        // Act
        var summary = new ListRegisteredBowlersSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
