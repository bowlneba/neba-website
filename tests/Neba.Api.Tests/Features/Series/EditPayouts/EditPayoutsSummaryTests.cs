using Neba.Api.Contracts.Series.EditPayouts;
using Neba.Api.Features.Series.EditPayouts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.EditPayouts;

[UnitTest]
[Component("Series")]
public sealed class EditPayoutsSummaryTests
{
    [Fact(DisplayName = "Constructor should set the Summary and a Description that names the permission")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new EditPayoutsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Series.ManagePayouts");
    }

    [Fact(DisplayName = "Constructor should register each response the endpoint can send")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new EditPayoutsSummary();

        // Assert
        summary.Responses.Keys.Order().ShouldBe([204, 400, 401, 403, 404, 409, 422]);
    }

    [Fact(DisplayName = "Constructor should give the request an example with a Version and a row")]
    public void Constructor_ShouldGiveTheRequestAnExample()
    {
        // Arrange & Act
        var summary = new EditPayoutsSummary();

        // Assert
        var example = summary.RequestExamples.Single().Value.ShouldBeOfType<EditPayoutsRequest>();
        example.Id.Length.ShouldBe(26);
        example.Payouts.Version.ShouldBe(3);
        example.Payouts.Amounts.Count.ShouldBe(1);
    }
}
