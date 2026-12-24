using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.UpdateFineTemplate;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.UpdateFineTemplate;

[UnitTest]
[Component("Fines")]
public sealed class UpdateFineTemplateEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<UpdateFineTemplateCommand, Updated>> _handler = new(MockBehavior.Strict);
    private UpdateFineTemplateCommand? _sent;

    private async Task<UpdateFineTemplateEndpoint> SendAsync(ErrorOr<Updated> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<UpdateFineTemplateCommand>(), ct))
            .Callback<UpdateFineTemplateCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<UpdateFineTemplateEndpoint>(_handler.Object);

        await endpoint.HandleAsync(UpdateFineTemplateRequestFactory.Create(isRetired: true), ct);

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
        _sent.FineTemplateId.ShouldBe(new FineTemplateId(UpdateFineTemplateRequestFactory.ValidFineTemplateId));
        _sent.Version.ShouldBe(UpdateFineTemplateRequestFactory.ValidVersion);
        _sent.IsRetired.ShouldBeTrue();
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
    }

    [Fact(DisplayName = "HandleAsync should return 404 for FineTemplateErrors.NotFound")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(FineTemplateErrors.NotFound(FineTemplateId.New()));

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should return 409 for FineTemplateErrors.ConcurrentChange")]
    public async Task HandleAsync_ShouldReturn409_WhenConcurrentChange()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(FineTemplateErrors.ConcurrentChange);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }

    [Fact(DisplayName = "HandleAsync should return 422 for FineTemplateErrors.NameRequired")]
    public async Task HandleAsync_ShouldReturn422_WhenNameRequired()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(FineTemplateErrors.NameRequired);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(422);
    }
}
