using Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxPayEntryCount;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxPayEntryCountSummaryTests
{
    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange

        // Act
        var summary = new GetTaxPayEntryCountSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }

    [Fact(DisplayName = "The description should say what counts as an entry")]
    public void Constructor_ShouldDescribeAnEntryAsAPaidBowler()
    {
        // Arrange

        // Act
        var summary = new GetTaxPayEntryCountSummary();

        // Assert
        summary.Description.ShouldContain("An entry is one paid bowler in one squad.");
        summary.Description.ShouldContain("no paid registrations");
    }
}