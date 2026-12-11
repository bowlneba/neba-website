using Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;
using Neba.Api.Tests.TestSupport;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.TwoFactor.VerifyTwoFactorCode;

[UnitTest]
[Component("Security")]
public sealed class VerifyTwoFactorCodeSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and each response it sends")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new VerifyTwoFactorCodeSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.Keys.Order().ShouldBe([200, 400, 401, 409, 422, 429]);
    }

    [Fact(DisplayName = "Constructor should declare the 200 response with its type")]
    public void Constructor_ShouldTypeTheSuccessResponse()
    {
        // Arrange & Act
        var summary = new VerifyTwoFactorCodeSummary();

        // Assert
        summary.ResponseType(200).Type.ShouldBe(typeof(Neba.Api.Contracts.Security.VerifyTwoFactorCode.VerifyTwoFactorCodeResponse));
    }

    [Fact(DisplayName = "Constructor should declare the 429 response as problem details")]
    public void Constructor_ShouldDeclareProblemDetails_WhenRateLimited()
    {
        // Arrange & Act
        var summary = new VerifyTwoFactorCodeSummary();

        // Assert
        var response = summary.ResponseType(429);
        response.Type.ShouldBe(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails));
        response.ContentTypes.ShouldBe(["application/problem+json"]);
    }
}
