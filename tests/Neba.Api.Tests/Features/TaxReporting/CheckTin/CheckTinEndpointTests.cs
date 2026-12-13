using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.CheckTin;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.CheckTin;

[UnitTest]
[Component("TaxReporting")]
public sealed class CheckTinEndpointTests
{
    private static readonly BowlerId Bowler = new("01JSTX1234567890ABCDEFGHJK");

    private static Mock<Neba.Api.Messaging.ICommandHandler<CheckTinCommand, TinCheckDto>> Handler()
        => new(MockBehavior.Strict);

    private static CheckTinRequest Request => new() { BowlerId = Bowler.Value.ToString() };

    [Fact(DisplayName = "Configure should register a POST route that needs the Tax.VerifyTin permission")]
    public void Configure_ShouldRegisterPermissionProtectedPostRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<CheckTinEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain("/tax-profiles/{bowlerId}/tin-checks");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.VerifyTin"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should send the bowler and map the check to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(new CheckTinCommand { BowlerId = Bowler }, ct))
            .ReturnsAsync(TinCheckDtoFactory.Bogus(1, 3151).Single());
        var endpoint = Factory.Create<CheckTinEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request, ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Theory(DisplayName = "A refusal should answer with its status code and message")]
    [InlineData(true, StatusCodes.Status404NotFound, TestDisplayName = "Unknown bowler")]
    [InlineData(false, StatusCodes.Status409Conflict, TestDisplayName = "A check is waiting")]
    public async Task HandleAsync_ShouldSendError(bool unknown, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var error = unknown ? TaxReportingErrors.BowlerNotFound(Bowler) : TinProfileErrors.CheckPending;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<CheckTinCommand>(), ct)).ReturnsAsync((ErrorOr<TinCheckDto>)error);
        var endpoint = Factory.Create<CheckTinEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);

        if (!unknown)
        {
            endpoint.ValidationFailures.ShouldHaveSingleItem().ErrorMessage.ShouldBe(error.Description);
        }
    }
}
