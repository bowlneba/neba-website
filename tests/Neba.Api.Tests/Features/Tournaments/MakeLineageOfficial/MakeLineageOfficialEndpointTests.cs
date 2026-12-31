using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.MakeLineageOfficial;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.MakeLineageOfficial;

[UnitTest]
[Component("Tournaments")]
public sealed class MakeLineageOfficialEndpointTests
{
    private MakeLineageOfficialCommand? _sent;

    private MakeLineageOfficialEndpoint CreateEndpoint(ErrorOr<Updated> result)
    {
        var handler = new Mock<NebaMessaging.ICommandHandler<MakeLineageOfficialCommand, Updated>>(
            MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<MakeLineageOfficialCommand>(), TestContext.Current.CancellationToken))
            .Callback<MakeLineageOfficialCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(result);

        return Factory.Create<MakeLineageOfficialEndpoint>(handler.Object);
    }

    [Fact(DisplayName = "HandleAsync should send the choices and answer 204")]
    public async Task HandleAsync_ShouldSendCommand()
    {
        // Arrange
        var endpoint = CreateEndpoint(Result.Updated);
        var request = MakeLineageOfficialRequestFactory.Create(includeSquads: true, acceptsProjected: true);

        // Act
        await endpoint.HandleAsync(request, TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        _sent.ShouldBe(new MakeLineageOfficialCommand
        {
            TournamentId = new TournamentId(request.TournamentId),
            IncludeSquads = true,
            AcceptsProjected = true
        });
    }

    [Theory(DisplayName = "HandleAsync should map each error to its status")]
    [InlineData("NotFound", StatusCodes.Status404NotFound)]
    [InlineData("Projected", StatusCodes.Status409Conflict)]
    public async Task HandleAsync_ShouldMapErrors(string error, int expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(error == "NotFound"
            ? TournamentErrors.TournamentNotFound(TournamentId.New())
            : TournamentLineageErrors.ProjectedNotAccepted);

        // Act
        await endpoint.HandleAsync(
            MakeLineageOfficialRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}
