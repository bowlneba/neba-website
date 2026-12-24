using Neba.Api.Features.Fines.DeleteFineTemplate;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Fines.DeleteFineTemplate;

[UnitTest]
[Component("Fines")]
public sealed class DeleteFineTemplateSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new DeleteFineTemplateSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "Constructor should set an example request")]
    public void Constructor_ShouldSetExampleRequest_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new DeleteFineTemplateSummary();

        // Assert
        summary.ExampleRequest.ShouldNotBeNull();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(204, TestDisplayName = "204")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(409, TestDisplayName = "409")]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange

        // Act
        var summary = new DeleteFineTemplateSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
