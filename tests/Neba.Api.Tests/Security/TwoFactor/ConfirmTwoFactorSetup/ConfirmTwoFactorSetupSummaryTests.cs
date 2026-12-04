using Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.TwoFactor.ConfirmTwoFactorSetup;

[UnitTest]
[Component("Security")]
public sealed class ConfirmTwoFactorSetupSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and each response it sends")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new ConfirmTwoFactorSetupSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.Keys.Order().ShouldBe([200, 400, 401, 409, 422]);
    }
}