using Neba.Api.Features.Fines.ListFineTemplates;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Fines.ListFineTemplates;

[UnitTest]
[Component("Fines")]
public sealed class ListFineTemplatesSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new ListFineTemplatesSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange

        // Act
        var summary = new ListFineTemplatesSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
