using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.ListFinalsReports;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListFinalsReports;

[UnitTest]
[Component("Tournaments")]
public sealed class ListFinalsReportsEndpointTests
{
    private static ListFinalsReportsEndpoint Endpoint(ErrorOr<IReadOnlyCollection<FinalsReportDto>> result)
    {
        var handler = new Mock<IQueryHandler<ListFinalsReportsQuery, ErrorOr<IReadOnlyCollection<FinalsReportDto>>>>(
            MockBehavior.Strict);
        handler.Setup(h => h.HandleAsync(It.IsAny<ListFinalsReportsQuery>(), TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

        return Factory.Create<ListFinalsReportsEndpoint>(handler.Object);
    }

    private static ListFinalsReportsRequest Request() => new() { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

    [Fact(DisplayName = "HandleAsync should return every report with its copy and rounds")]
    public async Task HandleAsync_ShouldReturnReports()
    {
        // Arrange
        var endpoint = Endpoint(FinalsReportDtoFactory.Bogus(3, 4141).ToErrorOr());

        // Act
        await endpoint.HandleAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should return 404 for an unknown tournament")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange
        var endpoint = Endpoint(Error.NotFound());

        // Act
        await endpoint.HandleAsync(Request(), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }
}