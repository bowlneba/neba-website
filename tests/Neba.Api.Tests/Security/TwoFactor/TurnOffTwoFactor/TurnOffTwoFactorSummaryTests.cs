using Neba.Api.Security.TwoFactor.TurnOffTwoFactor;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.TwoFactor.TurnOffTwoFactor;

[UnitTest]
[Component("Security")]
public sealed class TurnOffTwoFactorSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and each response it sends")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new TurnOffTwoFactorSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.Keys.Order().ShouldBe([200, 204, 400, 401, 409, 422]);
    }
}