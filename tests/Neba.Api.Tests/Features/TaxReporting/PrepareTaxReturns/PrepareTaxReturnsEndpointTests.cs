using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.PrepareTaxReturns;

[UnitTest]
[Component("TaxReporting")]
public sealed class PrepareTaxReturnsEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<PrepareTaxReturnsCommand, PreparedFilingDto>> Handler()
        => new(MockBehavior.Strict);

    private static PrepareTaxReturnsRequest Request()
        => new()
        {
            Year = 2026,
            Form = "1099-misc",
            Preparation = new() { OverrideReasons = [new() { BowlerId = "01000000000000000000000001", Reason = "By phone." }] },
        };

    [Fact(DisplayName = "Configure should register a POST route that needs Tax.File and a recent two-factor code")]
    public void Configure_ShouldRegisterMfaProtectedPostRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<PrepareTaxReturnsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/forms/{form}/returns");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["MfaPermission:Tax.File"]);
    }

    [Fact(DisplayName = "HandleAsync should answer 202 with the filing, and pass the reasons on")]
    public async Task HandleAsync_ShouldReturnQueued()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var filingId = TaxFilingId.New();
        PrepareTaxReturnsCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<PrepareTaxReturnsCommand>(), ct))
            .Callback((PrepareTaxReturnsCommand command, CancellationToken _) => captured = command)
            .ReturnsAsync((ErrorOr<PreparedFilingDto>)PreparedFilingDtoFactory.Create(filingId, 3));
        var endpoint = Factory.Create<PrepareTaxReturnsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status202Accepted);
        endpoint.Response.FilingId.ShouldBe(filingId.Value.ToString());
        endpoint.Response.ReturnCount.ShouldBe(3);
        captured.ShouldNotBeNull().OverrideReasons.Values.ShouldBe(["By phone."]);
    }

    [Theory(DisplayName = "A refusal should answer with the status that fits it")]
    [InlineData(true, 409, TestDisplayName = "Conflict")]
    [InlineData(false, 422, TestDisplayName = "Validation")]
    public async Task HandleAsync_ShouldMapError(bool conflict, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<PrepareTaxReturnsCommand>(), ct))
            .ReturnsAsync((ErrorOr<PreparedFilingDto>)(conflict
                ? TaxFilingRequestErrors.Busy
                : TaxReturnErrors.NameTooLong));
        var endpoint = Factory.Create<PrepareTaxReturnsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);
    }
}