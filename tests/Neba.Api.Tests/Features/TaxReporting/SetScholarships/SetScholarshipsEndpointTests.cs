using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Contracts.TaxReporting.SetScholarships;
using Neba.Api.Features.TaxReporting.SetScholarships;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.SetScholarships;

[UnitTest]
[Component("TaxReporting")]
public sealed class SetScholarshipsEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<SetScholarshipsCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    private static SetScholarshipsRequest Request()
        => new()
        {
            Year = 2026,
            BowlerId = "01JSTX1234567890ABCDEFGHJK",
            Scholarships = new SetScholarshipsInput
            {
                Marks = [new ScholarshipMarkInput { TournamentId = "01JSTX1234567890ABCDEFGHJM", IsScholarship = true }]
            }
        };

    [Fact(DisplayName = "Configure should register a PUT route that needs Tax.File")]
    public void Configure_ShouldRegisterProtectedPutRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<SetScholarshipsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/earnings/{bowlerId}/scholarships");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.File"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request and answer 204")]
    public async Task HandleAsync_ShouldMapCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        SetScholarshipsCommand? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<SetScholarshipsCommand>(), ct))
            .Callback((SetScholarshipsCommand command, CancellationToken _) => captured = command)
            .ReturnsAsync((ErrorOr<Updated>)Result.Updated);
        var endpoint = Factory.Create<SetScholarshipsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        var command = captured.ShouldNotBeNull();
        command.Year.ShouldBe(2026);
        command.BowlerId.Value.ToString().ShouldBe("01JSTX1234567890ABCDEFGHJK");
        var mark = command.Marks.ShouldHaveSingleItem();
        mark.TournamentId.Value.ToString().ShouldBe("01JSTX1234567890ABCDEFGHJM");
        mark.IsScholarship.ShouldBeTrue();
    }

    [Fact(DisplayName = "A bowler who cannot take scholarship money should get 409 with the reason")]
    public async Task HandleAsync_ShouldSendConflict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<SetScholarshipsCommand>(), ct))
            .ReturnsAsync((ErrorOr<Updated>)TournamentResultErrors.ScholarshipNotAllowed);
        var endpoint = Factory.Create<SetScholarshipsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        endpoint.ValidationFailures.ShouldHaveSingleItem()
            .ErrorMessage.ShouldBe(TournamentResultErrors.ScholarshipNotAllowed.Description);
    }

    [Fact(DisplayName = "A tournament that is not found should get 404")]
    public async Task HandleAsync_ShouldSendNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<SetScholarshipsCommand>(), ct))
            .ReturnsAsync((ErrorOr<Updated>)TournamentResultErrors.NotFound);
        var endpoint = Factory.Create<SetScholarshipsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}
