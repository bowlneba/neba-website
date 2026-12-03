using Neba.Api.ReferenceData.ListCanadianProvinces;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.ReferenceData.ListCanadianProvinces;

[UnitTest]
[Component("ReferenceData")]
public sealed class ListCanadianProvincesSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange

        // Act
        var summary = new ListCanadianProvincesSummary();

        // Assert
        summary.Summary.ShouldBe("Lists all Canadian provinces.");
        summary.Description.ShouldBe("Retrieves the full list of Canadian provinces and territories, for populating province dropdowns.");
    }

    [Fact(DisplayName = "Constructor should register only the 200 response")]
    public void Constructor_ShouldRegisterOkResponse()
    {
        // Arrange

        // Act
        var summary = new ListCanadianProvincesSummary();

        // Assert
        summary.Responses.Keys.ShouldBe([200]);
    }
}
