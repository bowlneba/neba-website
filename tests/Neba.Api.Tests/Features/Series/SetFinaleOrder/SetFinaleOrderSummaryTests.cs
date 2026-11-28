using Neba.Api.Contracts.Series.SetFinaleOrder;
using Neba.Api.Features.Series.SetFinaleOrder;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.SetFinaleOrder;

[UnitTest]
[Component("Series")]
public sealed class SetFinaleOrderSummaryTests
{
    [Fact(DisplayName = "Constructor should set the Summary and a Description that names the permission")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new SetFinaleOrderSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldContain("Series.ManageFinale");
    }

    [Fact(DisplayName = "Constructor should register 204, 400, 401, 403, 404, 409 and 422 responses")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new SetFinaleOrderSummary();

        // Assert
        summary.Responses.Keys.Order().ShouldBe([204, 400, 401, 403, 404, 409, 422]);
    }

    [Fact(DisplayName = "Constructor should give the request an example with a Version")]
    public void Constructor_ShouldGiveTheRequestAnExample()
    {
        // Arrange & Act
        var summary = new SetFinaleOrderSummary();

        // Assert
        var example = summary.RequestExamples.Single().Value.ShouldBeOfType<SetFinaleOrderRequest>();
        example.Id.Length.ShouldBe(26);
        example.FinishingOrder.Version.ShouldBe(3);
    }
}
