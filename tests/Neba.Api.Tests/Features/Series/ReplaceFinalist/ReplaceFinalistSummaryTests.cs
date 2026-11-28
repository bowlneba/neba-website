using Neba.Api.Contracts.Series.ReplaceFinalist;
using Neba.Api.Features.Series.ReplaceFinalist;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.ReplaceFinalist;

[UnitTest]
[Component("Series")]
public sealed class ReplaceFinalistSummaryTests
{
    [Fact(DisplayName = "Constructor should set the Summary and a Description that names the permission")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new ReplaceFinalistSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Series.ManageFinale");
    }

    [Fact(DisplayName = "Constructor should register 204, 400, 401, 403, 404, 409 and 422 responses")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new ReplaceFinalistSummary();

        // Assert
        summary.Responses.Keys.Order().ShouldBe([204, 400, 401, 403, 404, 409, 422]);
    }

    [Fact(DisplayName = "Constructor should give the request an example with a Version")]
    public void Constructor_ShouldGiveTheRequestAnExample()
    {
        // Arrange & Act
        var summary = new ReplaceFinalistSummary();

        // Assert
        var example = summary.RequestExamples.Single().Value.ShouldBeOfType<ReplaceFinalistRequest>();
        example.Id.Length.ShouldBe(26);
        example.Replacement.Version.ShouldBe(3);
    }
}
