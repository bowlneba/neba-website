using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.TwoFactor.SignInWithTwoFactor;

[UnitTest]
[Component("Security")]
public sealed class SignInWithTwoFactorSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and each response it sends")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new SignInWithTwoFactorSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.Keys.Order().ShouldBe([200, 400, 401, 409, 422, 429]);
    }
}