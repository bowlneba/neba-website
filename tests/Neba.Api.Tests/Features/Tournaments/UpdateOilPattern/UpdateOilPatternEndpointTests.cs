using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.UpdateOilPattern;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Kegel;
using Neba.TestFactory.OilPatterns;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.UpdateOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class UpdateOilPatternEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<UpdateOilPatternCommand, UpdatedOilPattern>> _handler =
        new(MockBehavior.Strict);

    private async Task<UpdateOilPatternEndpoint> SendAsync(ErrorOr<UpdatedOilPattern> answer)
    {
        var ct = TestContext.Current.CancellationToken;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<UpdateOilPatternCommand>(), ct))
            .ReturnsAsync(answer);
        var endpoint = Factory.Create<UpdateOilPatternEndpoint>(_handler.Object);

        await endpoint.HandleAsync(UpdateOilPatternRequestFactory.Create(), ct);

        return endpoint;
    }

    [Fact(DisplayName = "HandleAsync should map the request to the command and return 200 with the warnings")]
    public async Task HandleAsync_ShouldMapRequestAndReturnWarnings_WhenUpdateSucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var request = UpdateOilPatternRequestFactory.Create(
            oilPattern: OilPatternInputFactory.Create(kegelId: Guid.NewGuid()));
        UpdateOilPatternCommand? captured = null;
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<UpdateOilPatternCommand>(), ct))
            .Callback<UpdateOilPatternCommand, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(UpdatedOilPatternFactory.Create([KegelWarningFactory.Create()]));
        var endpoint = Factory.Create<UpdateOilPatternEndpoint>(_handler.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        captured.ShouldBe(new UpdateOilPatternCommand
        {
            OilPatternId = new OilPatternId(request.OilPatternId),
            Version = request.Version,
            Name = request.OilPattern.Name,
            Length = request.OilPattern.Length,
            Volume = request.OilPattern.Volume,
            LeftRatio = request.OilPattern.LeftRatio,
            RightRatio = request.OilPattern.RightRatio,
            KegelId = request.OilPattern.KegelId
        });
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        var warning = endpoint.Response.Warnings.ShouldHaveSingleItem();
        warning.KegelName.ShouldBe(KegelWarningFactory.ValidKegelName);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the pattern does not exist")]
    public async Task HandleAsync_ShouldReturn404_WhenPatternIsMissing()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(OilPatternErrors.NotFound(OilPatternId.New()));

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should return 409 when someone else changed the pattern")]
    public async Task HandleAsync_ShouldReturn409_WhenPatternChanged()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(OilPatternErrors.ConcurrentChange);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }

    [Fact(DisplayName = "HandleAsync should return 422 for a domain validation error")]
    public async Task HandleAsync_ShouldReturn422_WhenValueBreaksARule()
    {
        // Arrange

        // Act
        var endpoint = await SendAsync(OilPatternErrors.KegelIdNotFound);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(422);
    }
}
