using Neba.Api.Features.TaxReporting.ChangeLegalName;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.ChangeLegalName;

[UnitTest]
[Component("TaxReporting")]
public sealed class ChangeLegalNameSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new ChangeLegalNameSummary();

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
        var summary = new ChangeLegalNameSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
