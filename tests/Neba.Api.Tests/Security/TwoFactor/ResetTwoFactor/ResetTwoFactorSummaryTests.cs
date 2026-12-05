using Neba.Api.Security.TwoFactor.ResetTwoFactor;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.TwoFactor.ResetTwoFactor;

[UnitTest]
[Component("Security")]
public sealed class ResetTwoFactorSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and each response it sends")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new ResetTwoFactorSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.Keys.Order().ShouldBe([204, 400, 401, 403]);
    }
}