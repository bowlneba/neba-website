using Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.TwoFactor.ReplaceRecoveryCodes;

[UnitTest]
[Component("Security")]
public sealed class ReplaceRecoveryCodesSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and each response it sends")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new ReplaceRecoveryCodesSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.Keys.Order().ShouldBe([200, 400, 401, 409, 422]);
    }
}