using Neba.Api.Security.TwoFactor.GetTwoFactorStatus;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.TwoFactor.GetTwoFactorStatus;

[UnitTest]
[Component("Security")]
public sealed class GetTwoFactorStatusSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and each response it sends")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new GetTwoFactorStatusSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.Keys.Order().ShouldBe([200, 401]);
    }
}