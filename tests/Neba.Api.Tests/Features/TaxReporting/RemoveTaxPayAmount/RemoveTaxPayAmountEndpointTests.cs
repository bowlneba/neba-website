using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.RemoveTaxPayAmount;

[UnitTest]
[Component("TaxReporting")]
public sealed class RemoveTaxPayAmountEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<RemoveTaxPayAmountCommand, Deleted>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a DELETE route that needs Tax.EnterPay and no recent code")]
    public void Configure_ShouldRegisterProtectedRoute()
    {
        // Arrange

        // Act
        var endpoint = Factory.Create<RemoveTaxPayAmountEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("DELETE");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/pay/amounts/{bowlerId}");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.EnterPay"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and answer 204")]
    public async Task HandleAsync_ShouldMapCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        RemoveTaxPayAmountCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<RemoveTaxPayAmountCommand>(), ct))
            .Callback((RemoveTaxPayAmountCommand command, CancellationToken _) => captured = command)
            .ReturnsAsync((ErrorOr<Deleted>)Result.Deleted);
        var endpoint = Factory.Create<RemoveTaxPayAmountEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(RemoveTaxPayAmountRequestFactory.Create(version: 99), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        var command = captured.ShouldNotBeNull();
        command.Year.ShouldBe(2026);
        command.BowlerId.Value.ToString().ShouldBe(SetTaxPayAmountRequestFactory.ValidBowlerId);
        command.Version.ShouldBe(99u);
    }

    [Fact(DisplayName = "A stale version should get 409")]
    public async Task HandleAsync_ShouldSendConflict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<RemoveTaxPayAmountCommand>(), ct))
            .ReturnsAsync((ErrorOr<Deleted>)TaxPayErrors.AmountConcurrentChange);
        var endpoint = Factory.Create<RemoveTaxPayAmountEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(RemoveTaxPayAmountRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
    }
}
