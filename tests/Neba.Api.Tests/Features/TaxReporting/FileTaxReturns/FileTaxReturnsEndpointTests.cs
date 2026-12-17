using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.FileTaxReturns;

[UnitTest]
[Component("TaxReporting")]
public sealed class FileTaxReturnsEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<FileTaxReturnsCommand, QueuedFilingDto>> Handler()
        => new(MockBehavior.Strict);

    private static FileTaxReturnsRequest Request()
        => new() { Year = 2026, Form = "1099-misc", Transmission = new() { ExpectedCount = 3 } };

    [Fact(DisplayName = "Configure should register a POST route that needs Tax.File and a recent two-factor code")]
    public void Configure_ShouldRegisterMfaProtectedPostRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<FileTaxReturnsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/forms/{form}/transmissions");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["MfaPermission:Tax.File"]);
    }

    [Fact(DisplayName = "HandleAsync should answer 202 with the filing, and pass the count on")]
    public async Task HandleAsync_ShouldReturnQueued()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var filingId = TaxFilingId.New();
        FileTaxReturnsCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<FileTaxReturnsCommand>(), ct))
            .Callback((FileTaxReturnsCommand command, CancellationToken _) => captured = command)
            .ReturnsAsync((ErrorOr<QueuedFilingDto>)QueuedFilingDtoFactory.Create(filingId));
        var endpoint = Factory.Create<FileTaxReturnsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status202Accepted);
        endpoint.Response.FilingId.ShouldBe(filingId.Value.ToString());
        captured.ShouldNotBeNull().ExpectedCount.ShouldBe(3);
    }

    [Fact(DisplayName = "A refusal should answer 409")]
    public async Task HandleAsync_ShouldMapConflict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<FileTaxReturnsCommand>(), ct))
            .ReturnsAsync((ErrorOr<QueuedFilingDto>)TaxFilingRequestErrors.Busy);
        var endpoint = Factory.Create<FileTaxReturnsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
    }
}