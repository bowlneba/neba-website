using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.DiscardTaxReturnDrafts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.DiscardTaxReturnDrafts;

[UnitTest]
[Component("TaxReporting")]
public sealed class DiscardTaxReturnDraftsEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<DiscardTaxReturnDraftsCommand, Deleted>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a DELETE route that needs Tax.File and a recent two-factor code")]
    public void Configure_ShouldRegisterMfaProtectedDeleteRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<DiscardTaxReturnDraftsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("DELETE");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/forms/{form}/drafts");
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
        handler.Setup(h => h.HandleAsync(It.IsAny<DiscardTaxReturnDraftsCommand>(), ct)).ReturnsAsync(result);
        var endpoint = Factory.Create<DiscardTaxReturnDraftsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new DiscardTaxReturnDraftsRequest { Year = 2026, Form = "1099-misc" }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);
    }
}
