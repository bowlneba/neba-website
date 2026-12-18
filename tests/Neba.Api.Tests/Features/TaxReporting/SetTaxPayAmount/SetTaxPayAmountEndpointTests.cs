using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.SetTaxPayAmount;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.SetTaxPayAmount;

[UnitTest]
[Component("TaxReporting")]
public sealed class SetTaxPayAmountEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<SetTaxPayAmountCommand, SavedTaxPayAmountDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route that needs Tax.EnterPay and no recent code")]
    public void Configure_ShouldRegisterProtectedRoute()
    {
        // Arrange

        // Act
        var endpoint = Factory.Create<SetTaxPayAmountEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/pay/amounts/{bowlerId}");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.EnterPay"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request and the caller to the command and answer 200")]
    public async Task HandleAsync_ShouldMapCommandAndResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        SetTaxPayAmountCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<SetTaxPayAmountCommand>(), ct))
            .Callback((SetTaxPayAmountCommand command, CancellationToken _) => captured = command)
            .ReturnsAsync((ErrorOr<SavedTaxPayAmountDto>)new SavedTaxPayAmountDto(
                2_500m, 640, "staff@example.com", TaxPayAmountFactory.ValidEnteredAtUtc, 1235, true));
        var endpoint = Factory.Create<SetTaxPayAmountEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SetTaxPayAmountRequestFactory.Create(amount: 2_500m, expectedVersion: 1234), ct);

        // Assert
        var command = captured.ShouldNotBeNull();
        command.Year.ShouldBe(2026);
        command.BowlerId.Value.ToString().ShouldBe(SetTaxPayAmountRequestFactory.ValidBowlerId);
        command.Amount.ShouldBe(2_500m);
        command.ExpectedVersion.ShouldBe(1234u);
        await Verify(endpoint.Response);
    }

    [Theory(DisplayName = "HandleAsync should answer a refusal with its status")]
    [InlineData("conflict", StatusCodes.Status409Conflict, TestDisplayName = "Stale page")]
    [InlineData("validation", StatusCodes.Status422UnprocessableEntity, TestDisplayName = "Bowler cannot be chosen")]
    [InlineData("notFound", StatusCodes.Status404NotFound, TestDisplayName = "Unknown bowler")]
    public async Task HandleAsync_ShouldSendError(string kind, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var error = kind switch
        {
            "conflict" => TaxPayErrors.AmountConcurrentChange,
            "validation" => TaxPayErrors.AmountInvalid,
            _ => Error.NotFound("TaxReporting.Bowler.NotFound", "Not found.")
        };
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<SetTaxPayAmountCommand>(), ct))
            .ReturnsAsync((ErrorOr<SavedTaxPayAmountDto>)error);
        var endpoint = Factory.Create<SetTaxPayAmountEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SetTaxPayAmountRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);
    }
}
