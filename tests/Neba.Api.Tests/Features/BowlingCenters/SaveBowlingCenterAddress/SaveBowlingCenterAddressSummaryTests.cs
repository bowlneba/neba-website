using Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.BowlingCenters.SaveBowlingCenterAddress;

[UnitTest]
[Component("BowlingCenters")]
public sealed class SaveBowlingCenterAddressSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new SaveBowlingCenterAddressSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(204, TestDisplayName = "204")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(404, TestDisplayName = "404")]
    [InlineData(409, TestDisplayName = "409")]
    [InlineData(422, TestDisplayName = "422")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange & Act
        var summary = new SaveBowlingCenterAddressSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
