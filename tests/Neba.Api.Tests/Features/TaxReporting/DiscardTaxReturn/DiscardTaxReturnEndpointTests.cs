using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.DiscardTaxReturn;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.DiscardTaxReturn;

[UnitTest]
[Component("TaxReporting")]
public sealed class DiscardTaxReturnEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<DiscardTaxReturnCommand, Deleted>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a DELETE route that needs Tax.File and a recent two-factor code")]
    public void Configure_ShouldRegisterMfaProtectedDeleteRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<DiscardTaxReturnEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("DELETE");
        endpoint.Definition.Routes.ShouldContain("/tax-returns/{id}");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["MfaPermission:Tax.File"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Theory(DisplayName = "HandleAsync should answer 204, or the status that fits the refusal")]
    [InlineData(null, 204, TestDisplayName = "Discarded")]
    [InlineData("conflict", 409, TestDisplayName = "Conflict")]
    [InlineData("forbidden", 403, TestDisplayName = "Forbidden")]
    public async Task HandleAsync_ShouldMapResult(string? failure, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        ErrorOr<Deleted> result = failure switch
        {
            "conflict" => TaxFilingRequestErrors.Busy,
            "forbidden" => Error.Forbidden("Test.Forbidden", "No."),
            _ => Result.Deleted,
        };
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<DiscardTaxReturnCommand>(), ct)).ReturnsAsync(result);
        var endpoint = Factory.Create<DiscardTaxReturnEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new DiscardTaxReturnRequest { Id = "01000000000000000000000003" }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);
    }
}
