using Neba.Api.Features.Tournaments.SaveFinalsReport;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.SaveFinalsReport;

[UnitTest]
[Component("Tournaments")]
public sealed class SaveFinalsReportSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new SaveFinalsReportSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "Constructor should set an example request")]
    public void Constructor_ShouldSetExampleRequest_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new SaveFinalsReportSummary();

        // Assert
        summary.ExampleRequest.ShouldBeOfType<SaveFinalsReportRequest>();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(404, TestDisplayName = "404")]
    [InlineData(409, TestDisplayName = "409")]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange

        // Act
        var summary = new SaveFinalsReportSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}