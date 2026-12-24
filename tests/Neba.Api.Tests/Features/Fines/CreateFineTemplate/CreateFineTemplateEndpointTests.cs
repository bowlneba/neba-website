using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.CreateFineTemplate;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines.CreateFineTemplate;

[UnitTest]
[Component("Fines")]
public sealed class CreateFineTemplateEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<CreateFineTemplateCommand, FineTemplateId>> _handler = new(MockBehavior.Strict);
    private CreateFineTemplateCommand? _sent;

    private async Task<CreateFineTemplateEndpoint> SendAsync(ErrorOr<FineTemplateId> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<CreateFineTemplateCommand>(), ct))
            .Callback<CreateFineTemplateCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<CreateFineTemplateEndpoint>(_handler.Object);

        await endpoint.HandleAsync(CreateFineTemplateRequestFactory.Create(), ct);

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and answer 201")]
    public async Task HandleAsync_ShouldMapRequest_WhenSuccessful()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(new FineTemplateId(CreatedFineTemplateResponseFactory.ValidId));

        // Assert
        _sent.ShouldNotBeNull();
        _sent.Name.ShouldBe(FineTemplateFactory.ValidName);
        _sent.Description.ShouldBe(FineTemplateFactory.ValidDescription);
        _sent.DefaultAmount.ShouldBe(FineTemplateFactory.ValidDefaultAmount);
        endpoint.Response.Id.ShouldBe(CreatedFineTemplateResponseFactory.ValidId);
        endpoint.HttpContext.Response.StatusCode.ShouldBe(201);
    }

    [Fact(DisplayName = "HandleAsync should return 409 for FineTemplateErrors.NameTaken")]
    public async Task HandleAsync_ShouldReturn409_WhenNameTaken()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(FineTemplateErrors.NameTaken);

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
