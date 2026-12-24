using ErrorOr;
using FastEndpoints;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.GiveFine;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.GiveFine;

[UnitTest]
[Component("Fines")]
public sealed class GiveFineEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<GiveFineCommand, BowlerFineId>> _handler = new(MockBehavior.Strict);
    private GiveFineCommand? _sent;

    private async Task<GiveFineEndpoint> SendAsync(ErrorOr<BowlerFineId> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<GiveFineCommand>(), ct))
            .Callback<GiveFineCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<GiveFineEndpoint>(_handler.Object);

        await endpoint.HandleAsync(GiveFineRequestFactory.Create(), ct);

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and answer 201")]
    public async Task HandleAsync_ShouldMapRequest_WhenSuccessful()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(new BowlerFineId(GivenFineResponseFactory.ValidId));

        // Assert
        _sent.ShouldNotBeNull();
        _sent.TournamentId.ShouldBe(new TournamentId(GiveFineRequestFactory.ValidId));
        _sent.BowlerId.ShouldBe(new BowlerId(GiveFineRequestFactory.ValidId));
        _sent.FineTemplateId.ShouldBe(new FineTemplateId(BowlerFineInputFactory.ValidId));
        _sent.Amount.ShouldBe(FineTemplateFactory.ValidDefaultAmount);
        _sent.SquadId.ShouldBeNull();
        endpoint.Response.Id.ShouldBe(GivenFineResponseFactory.ValidId);
        endpoint.HttpContext.Response.StatusCode.ShouldBe(201);
    }

    [Fact(DisplayName = "HandleAsync should return 404 for BowlerFineErrors.TournamentNotFound")]
    public async Task HandleAsync_ShouldReturn404_WhenTournamentNotFound()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.TournamentNotFound(TournamentId.New()));

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should return 409 for BowlerFineErrors.TournamentCancelled")]
    public async Task HandleAsync_ShouldReturn409_WhenTournamentCancelled()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.TournamentCancelled);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }

    [Fact(DisplayName = "HandleAsync should return 422 for BowlerFineErrors.BowlerNotSelectable")]
    public async Task HandleAsync_ShouldReturn422_WhenBowlerNotSelectable()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.BowlerNotSelectable);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(422);
    }
}
