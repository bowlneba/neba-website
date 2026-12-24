using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.DeleteFineTemplate;
using Neba.TestFactory.Attributes;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.DeleteFineTemplate;

[UnitTest]
[Component("Fines")]
public sealed class DeleteFineTemplateEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<DeleteFineTemplateCommand, Deleted>> _handler = new(MockBehavior.Strict);
    private DeleteFineTemplateCommand? _sent;

    private async Task<DeleteFineTemplateEndpoint> SendAsync(ErrorOr<Deleted> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<DeleteFineTemplateCommand>(), ct))
            .Callback<DeleteFineTemplateCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<DeleteFineTemplateEndpoint>(_handler.Object);

        await endpoint.HandleAsync(new DeleteFineTemplateRequest { FineTemplateId = "01MAJNHX00GSTKNDXGQV1KTCZM" }, ct);

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and answer 204")]
    public async Task HandleAsync_ShouldMapRequest_WhenSuccessful()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(Result.Deleted);

        // Assert
        _sent.ShouldNotBeNull();
        _sent.FineTemplateId.ShouldBe(new FineTemplateId("01MAJNHX00GSTKNDXGQV1KTCZM"));
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
    }

    [Fact(DisplayName = "HandleAsync should return 409 for FineTemplateErrors.HasBeenGiven")]
    public async Task HandleAsync_ShouldReturn409_WhenHasBeenGiven()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(FineTemplateErrors.HasBeenGiven);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }
}
