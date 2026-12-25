using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.EditFine;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.EditFine;

[UnitTest]
[Component("Fines")]
public sealed class EditFineEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<EditFineCommand, Updated>> _handler = new(MockBehavior.Strict);
    private EditFineCommand? _sent;

    private async Task<EditFineEndpoint> SendAsync(ErrorOr<Updated> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<EditFineCommand>(), ct))
            .Callback<EditFineCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<EditFineEndpoint>(_handler.Object);

        await endpoint.HandleAsync(EditFineRequestFactory.Create(), ct);

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and answer 204")]
    public async Task HandleAsync_ShouldMapRequest_WhenSuccessful()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(Result.Updated);

        // Assert
        _sent.ShouldNotBeNull();
        _sent.FineId.ShouldBe(new BowlerFineId(EditFineRequestFactory.ValidId));
        _sent.Version.ShouldBe(EditFineRequestFactory.ValidVersion);
        _sent.FineTemplateId.ShouldBe(new FineTemplateId(BowlerFineInputFactory.ValidId));
        _sent.Amount.ShouldBe(FineTemplateFactory.ValidDefaultAmount);
        _sent.SquadId.ShouldBeNull();
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
    }

    [Fact(DisplayName = "HandleAsync should return 404 for BowlerFineErrors.NotFound")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.NotFound(BowlerFineId.New()));

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should return 409 for BowlerFineErrors.ConcurrentChange")]
    public async Task HandleAsync_ShouldReturn409_WhenConcurrentChange()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.ConcurrentChange);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }

    [Fact(DisplayName = "HandleAsync should return 422 for BowlerFineErrors.SquadNotInTournament")]
    public async Task HandleAsync_ShouldReturn422_WhenSquadNotInTournament()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(BowlerFineErrors.SquadNotInTournament);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(422);
    }
}