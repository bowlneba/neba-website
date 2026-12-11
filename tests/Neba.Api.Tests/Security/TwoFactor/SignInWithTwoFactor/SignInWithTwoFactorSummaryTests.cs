using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
using Neba.Api.Tests.TestSupport;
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

    [Fact(DisplayName = "Constructor should declare the 429 response as problem details")]
    public void Constructor_ShouldDeclareProblemDetails_WhenRateLimited()
    {
        // Arrange & Act
        var summary = new SignInWithTwoFactorSummary();

        // Assert
        var response = summary.ResponseType(429);
        response.Type.ShouldBe(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails));
        response.ContentTypes.ShouldBe(["application/problem+json"]);
    }
}