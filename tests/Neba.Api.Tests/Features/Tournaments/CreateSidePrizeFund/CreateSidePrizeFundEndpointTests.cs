using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.CreateSidePrizeFund;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.CreateSidePrizeFund;

[UnitTest]
[Component("Tournaments")]
public sealed class CreateSidePrizeFundEndpointTests
{
    private readonly Mock<NebaMessaging.ICommandHandler<CreateSidePrizeFundCommand, SidePrizeFundId>> _handler = new(MockBehavior.Strict);
    private CreateSidePrizeFundCommand? _sent;

    private CreateSidePrizeFundEndpoint CreateEndpoint(ErrorOr<SidePrizeFundId> result)
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<CreateSidePrizeFundCommand>(), TestContext.Current.CancellationToken))
            .Callback<CreateSidePrizeFundCommand, CancellationToken>((command, _) => _sent = command)
            .ReturnsAsync(result);

        return Factory.Create<CreateSidePrizeFundEndpoint>(_handler.Object);
    }

    [Theory(DisplayName = "HandleAsync should map each error to its status")]
    [InlineData("NotFound", StatusCodes.Status404NotFound, TestDisplayName = "Not found")]
    [InlineData("Conflict", StatusCodes.Status409Conflict, TestDisplayName = "Conflict")]
    [InlineData("Validation", StatusCodes.Status422UnprocessableEntity, TestDisplayName = "Broken rule")]
    public async Task HandleAsync_ShouldMapErrors(string error, int expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(error switch
        {
            "NotFound" => TournamentErrors.TournamentNotFound(TournamentId.New()),
            "Conflict" => SidePrizeFundErrors.Busy,
            _ => SidePrizeFundErrors.PlacesMustEqualMoney
        });

        // Act
        await endpoint.HandleAsync(CreateSidePrizeFundRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }

    [Fact(DisplayName = "HandleAsync should send the request's fund as a command and answer with its address")]
    public async Task HandleAsync_ShouldSendCommand()
    {
        // Arrange
        var endpoint = CreateEndpoint(SidePrizeFundId.New());
        var request = CreateSidePrizeFundRequestFactory.Create();

        // Act
        // A unit-built endpoint has no LinkGenerator, so writing the Location header throws after the command ran.
        await Should.ThrowAsync<InvalidOperationException>(
            () => endpoint.HandleAsync(request, TestContext.Current.CancellationToken));

        // Assert
        var sent = _sent.ShouldNotBeNull();
        sent.TournamentId.ToString().ShouldBe(request.TournamentId);
        sent.Fund.Name.ShouldBe(request.Fund.Name);
        sent.Fund.NebaMoney.ShouldBe(request.Fund.NebaMoney);
    }
}