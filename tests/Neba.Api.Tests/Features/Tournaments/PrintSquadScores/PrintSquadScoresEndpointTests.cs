using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrintSquadScores;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.PrintSquadScores;

[UnitTest]
[Component("Tournaments")]
public sealed class PrintSquadScoresEndpointTests
{
    private static Mock<IQueryHandler<PrintSquadScoresQuery, ErrorOr<SquadScoreSheetFileDto>>> HandlerReturning(
        ErrorOr<SquadScoreSheetFileDto> result,
        CancellationToken ct,
        Action<PrintSquadScoresQuery>? capture = null)
    {
        var mock = new Mock<IQueryHandler<PrintSquadScoresQuery, ErrorOr<SquadScoreSheetFileDto>>>(MockBehavior.Strict);
        mock.Setup(handler => handler.HandleAsync(It.IsAny<PrintSquadScoresQuery>(), ct))
            .Callback<PrintSquadScoresQuery, CancellationToken>((query, _) => capture?.Invoke(query))
            .ReturnsAsync(result);
        return mock;
    }

    private static PrintSquadScoresRequest Request(TournamentId? id = null, SquadId? squadId = null)
        => new()
        {
            TournamentId = (id ?? TournamentId.New()).Value.ToString(),
            SquadId = (squadId ?? SquadId.New()).Value.ToString()
        };

    [Fact(DisplayName = "HandleAsync should send the PDF with its file name")]
    public async Task HandleAsync_ShouldSendThePdf_WhenQuerySucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var file = new SquadScoreSheetFileDto([0x25, 0x50, 0x44, 0x46], "squad-scores-2027-01-09-0900.pdf");
        await using var body = new MemoryStream();
        var endpoint = Factory.Create<PrintSquadScoresEndpoint>(
            context => context.Response.Body = body, HandlerReturning(file, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.ContentType.ShouldBe("application/pdf");
        endpoint.HttpContext.Response.Headers.ContentDisposition.ToString().ShouldContain(file.FileName);
        body.ToArray().ShouldBe(file.Content);
    }

    [Fact(DisplayName = "HandleAsync should pass the route IDs to the query")]
    public async Task HandleAsync_ShouldBuildQuery_WhenRouteHasIds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournamentId = TournamentId.New();
        var squadId = SquadId.New();
        PrintSquadScoresQuery? captured = null;
        var handler = HandlerReturning(new SquadScoreSheetFileDto([1], "squad-scores.pdf"), ct, query => captured = query);
        var endpoint = Factory.Create<PrintSquadScoresEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(tournamentId, squadId), ct);

        // Assert
        captured.ShouldNotBeNull();
        captured.TournamentId.ShouldBe(tournamentId);
        captured.SquadId.ShouldBe(squadId);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the squad does not exist")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endpoint = Factory.Create<PrintSquadScoresEndpoint>(HandlerReturning(Error.NotFound(), ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should return 500 when the query returns a non-NotFound error")]
    public async Task HandleAsync_ShouldReturn500_WhenQueryReturnsOtherError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endpoint = Factory.Create<PrintSquadScoresEndpoint>(
            HandlerReturning(Error.Unexpected(description: "An unexpected error occurred."), ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(500);
    }
}
