using Neba.Api.Features.Series.GetPrizeFund;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.GetPrizeFund;

[UnitTest]
[Component("Series")]
public sealed class GetPrizeFundSummaryTests
{
    [Fact(DisplayName = "Constructor should set the Summary and a Description that names the permission")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new GetPrizeFundSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Series.ManagePayouts");
    }

    [Fact(DisplayName = "Constructor should register each response the endpoint can send")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new GetPrizeFundSummary();

        // Assert
        summary.Responses.Keys.Order().ShouldBe([200, 400, 401, 403, 404]);
    }
}
