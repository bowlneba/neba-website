using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.OrderMailedCopy;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.OrderMailedCopy;

[UnitTest]
[Component("TaxReporting")]
public sealed class OrderMailedCopyEndpointTests
{
    private const string Id = "01000000000000000000000006";

    private static Mock<Neba.Api.Messaging.ICommandHandler<OrderMailedCopyCommand, MailOrderDto>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a POST route that needs Tax.File and a recent two-factor code")]
    public void Configure_ShouldRegisterMfaProtectedPostRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<OrderMailedCopyEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain("/tax-returns/{id}/mailed-copy");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["MfaPermission:Tax.File"]);
    }

    [Theory(DisplayName = "HandleAsync should answer 202 for a new order and 204 for one already placed")]
    [InlineData(false, 202, TestDisplayName = "New")]
    [InlineData(true, 204, TestDisplayName = "Already ordered")]
    public async Task HandleAsync_ShouldAnswerByResult(bool already, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<OrderMailedCopyCommand>(), ct))
            .ReturnsAsync((ErrorOr<MailOrderDto>)MailOrderDtoFactory.Create(already));
        var endpoint = Factory.Create<OrderMailedCopyEndpoint>(
            context => context.Response.Body = new MemoryStream(), handler.Object);

        // Act
        await endpoint.HandleAsync(new OrderMailedCopyRequest { Id = Id }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);
    }

    [Fact(DisplayName = "A refusal should answer 409")]
    public async Task HandleAsync_ShouldMapConflict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<OrderMailedCopyCommand>(), ct))
            .ReturnsAsync((ErrorOr<MailOrderDto>)TaxFilingRequestErrors.MailNoCredit);
        var endpoint = Factory.Create<OrderMailedCopyEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new OrderMailedCopyRequest { Id = Id }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
    }
}