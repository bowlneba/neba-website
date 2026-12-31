using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrintLineage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.PrintLineage;

[UnitTest]
[Component("Tournaments")]
public sealed class PrintLineageEndpointTests
{
    private const string Id = SetLineageAmountsRequestFactory.ValidTournamentId;

    private PrintLineageQuery? _sent;

    private PrintLineageEndpoint CreateEndpoint(ErrorOr<LineageFileDto> result)
    {
        var handler = new Mock<NebaMessaging.IQueryHandler<PrintLineageQuery, ErrorOr<LineageFileDto>>>(
            MockBehavior.Strict);
        handler
            .Setup(h => h.HandleAsync(It.IsAny<PrintLineageQuery>(), TestContext.Current.CancellationToken))
            .Callback<PrintLineageQuery, CancellationToken>((query, _) => _sent = query)
            .ReturnsAsync(result);

        return Factory.Create<PrintLineageEndpoint>(handler.Object);
    }

    [Theory(DisplayName = "HandleAsync should send the PDF, with squads only when asked")]
    [InlineData(null, false)]
    [InlineData(true, true)]
    public async Task HandleAsync_ShouldSendPdf(bool? asked, bool expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(new LineageFileDto([1, 2, 3], "lineage-2026-07-11.pdf"));
        endpoint.HttpContext.Response.Body = new MemoryStream();

        // Act
        await endpoint.HandleAsync(
            new PrintLineageRequest { TournamentId = Id, IncludeSquads = asked },
            TestContext.Current.CancellationToken);

        // Assert
        _sent.ShouldBe(new PrintLineageQuery { TournamentId = new TournamentId(Id), IncludeSquads = expected });
        endpoint.HttpContext.Response.ContentType.ShouldBe("application/pdf");
        ((MemoryStream)endpoint.HttpContext.Response.Body).ToArray().ShouldBe([1, 2, 3]);
    }

    [Theory(DisplayName = "HandleAsync should map each error to its status")]
    [InlineData("NotFound", StatusCodes.Status404NotFound)]
    [InlineData("Cancelled", StatusCodes.Status409Conflict)]
    [InlineData("Failure", StatusCodes.Status500InternalServerError)]
    public async Task HandleAsync_ShouldMapErrors(string error, int expected)
    {
        // Arrange
        var endpoint = CreateEndpoint(error switch
        {
            "NotFound" => TournamentErrors.TournamentNotFound(TournamentId.New()),
            "Cancelled" => TournamentLineageErrors.Cancelled,
            _ => Error.Failure("Lineage.Unreadable", "Broken.")
        });

        // Act
        await endpoint.HandleAsync(
            new PrintLineageRequest { TournamentId = Id }, TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(expected);
    }
}
