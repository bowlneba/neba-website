using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.MarkTaxReturnCorrected;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.MarkTaxReturnCorrected;

[UnitTest]
[Component("TaxReporting")]
public sealed class MarkTaxReturnCorrectedEndpointTests
{
    private const string Id = "01000000000000000000000006";

    private static Mock<Neba.Api.Messaging.ICommandHandler<MarkTaxReturnCorrectedCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route that needs Tax.File and a recent two-factor code")]
    public void Configure_ShouldRegisterMfaProtectedPutRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<MarkTaxReturnCorrectedEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/tax-returns/{id}/correction");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["MfaPermission:Tax.File"]);
    }

    [Fact(DisplayName = "A marked return should answer 204")]
    public async Task HandleAsync_ShouldAnswerNoContent()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<MarkTaxReturnCorrectedCommand>(), ct))
            .ReturnsAsync((ErrorOr<Updated>)Result.Updated);
        var endpoint = Factory.Create<MarkTaxReturnCorrectedEndpoint>(
            context => context.Response.Body = new MemoryStream(), handler.Object);

        // Act
        await endpoint.HandleAsync(new MarkTaxReturnCorrectedRequest { Id = Id }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
    }

    [Fact(DisplayName = "A return that is not flagged should answer 409")]
    public async Task HandleAsync_ShouldMapConflict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<MarkTaxReturnCorrectedCommand>(), ct))
            .ReturnsAsync((ErrorOr<Updated>)TaxReturnErrors.NotFlagged);
        var endpoint = Factory.Create<MarkTaxReturnCorrectedEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new MarkTaxReturnCorrectedRequest { Id = Id }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
    }
}
