using Neba.Api.Contracts.Series.EditPrizeFund;
using Neba.Api.Features.Series.EditPrizeFund;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.EditPrizeFund;

[UnitTest]
[Component("Series")]
public sealed class EditPrizeFundSummaryTests
{
    [Fact(DisplayName = "Constructor should set the Summary and a Description that names the permission")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new EditPrizeFundSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Series.ManagePayouts");
    }

    [Fact(DisplayName = "Constructor should register each response the endpoint can send")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new EditPrizeFundSummary();

        // Assert
        summary.Responses.Keys.Order().ShouldBe([204, 400, 401, 403, 404, 409, 422]);
    }

    [Fact(DisplayName = "Constructor should give the request an example with a Version and a row")]
    public void Constructor_ShouldGiveTheRequestAnExample()
    {
        // Arrange & Act
        var summary = new EditPrizeFundSummary();

        // Assert
        var example = summary.RequestExamples.Single().Value.ShouldBeOfType<EditPrizeFundRequest>();
        example.Id.Length.ShouldBe(26);
        example.PrizeFund.Version.ShouldBe(3);
        example.PrizeFund.Amounts.Count.ShouldBe(1);
    }
}
