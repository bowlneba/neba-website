using Neba.Api.Security.TwoFactor.StartTwoFactorSetup;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.TwoFactor.StartTwoFactorSetup;

[UnitTest]
[Component("Security")]
public sealed class StartTwoFactorSetupSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and each response it sends")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new StartTwoFactorSetupSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.Keys.Order().ShouldBe([200, 400, 401, 409, 422]);
    }
}