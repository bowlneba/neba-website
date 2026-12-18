using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.MarkTaxPayComplete;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.MarkTaxPayComplete;

[UnitTest]
[Component("TaxReporting")]
public sealed class MarkTaxPayCompleteEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<MarkTaxPayCompleteCommand, CompletedTaxPayDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route that needs Tax.EnterPay and no recent code")]
    public void Configure_ShouldRegisterProtectedRoute()
    {
        // Arrange

        // Act
        var endpoint = Factory.Create<MarkTaxPayCompleteEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/pay/completion");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.EnterPay"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should pass the acknowledgement and answer with the mark")]
    public async Task HandleAsync_ShouldMapCommandAndResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        MarkTaxPayCompleteCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<MarkTaxPayCompleteCommand>(), ct))
            .Callback((MarkTaxPayCompleteCommand command, CancellationToken _) => captured = command)
            .ReturnsAsync((ErrorOr<CompletedTaxPayDto>)new CompletedTaxPayDto(
                "staff@example.com", TaxPayYearFactory.ValidCompletedAtUtc));
        var endpoint = Factory.Create<MarkTaxPayCompleteEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(MarkTaxPayCompleteRequestFactory.Create(acknowledgeWarnings: true), ct);

        // Assert
        var command = captured.ShouldNotBeNull();
        command.Year.ShouldBe(2026);
        command.AcknowledgeWarnings.ShouldBeTrue();
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "Unacknowledged warnings should get 409")]
    public async Task HandleAsync_ShouldSendConflict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<MarkTaxPayCompleteCommand>(), ct))
            .ReturnsAsync((ErrorOr<CompletedTaxPayDto>)TaxPayErrors.YearWarningsNotAcknowledged);
        var endpoint = Factory.Create<MarkTaxPayCompleteEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(MarkTaxPayCompleteRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
    }
}
