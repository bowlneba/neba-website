using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SaveFinalsReport;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SaveFinalsReport;

[UnitTest]
[Component("Tournaments")]
public sealed class SaveFinalsReportEndpointTests
{
    private static Mock<Neba.Api.Messaging.ICommandHandler<SaveFinalsReportCommand, SavedFinalsReportDto>> HandlerReturning(
        ErrorOr<SavedFinalsReportDto> result,
        CancellationToken ct,
        Action<SaveFinalsReportCommand>? capture = null)
    {
        var mock = new Mock<Neba.Api.Messaging.ICommandHandler<SaveFinalsReportCommand, SavedFinalsReportDto>>(MockBehavior.Strict);
        mock.Setup(handler => handler.HandleAsync(It.IsAny<SaveFinalsReportCommand>(), ct))
            .Callback<SaveFinalsReportCommand, CancellationToken>((command, _) => capture?.Invoke(command))
            .ReturnsAsync(result);
        return mock;
    }

    private static SaveFinalsReportRequest Request(string report = "cut-sheet", TournamentId? id = null)
        => new() { TournamentId = (id ?? TournamentId.New()).Value.ToString(), Report = report };

    [Fact(DisplayName = "HandleAsync should answer with the saved copy")]
    public async Task HandleAsync_ShouldSendTheSavedCopy_WhenSaved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var saved = SaveFinalsReportDtoFactory.Create(
            outdatedAtUtc: SaveFinalsReportDtoFactory.ValidSavedAtUtc.AddHours(1));
        var tournamentId = TournamentId.New();
        SaveFinalsReportCommand? captured = null;
        var endpoint = Factory.Create<SaveFinalsReportEndpoint>(
            HandlerReturning(saved, ct, command => captured = command).Object);

        // Act
        await endpoint.HandleAsync(Request("bracket", tournamentId), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        endpoint.Response.ArtifactId.ShouldBe(saved.ArtifactId);
        endpoint.Response.SavedAtUtc.ShouldBe(saved.SavedAtUtc);
        endpoint.Response.OutdatedAtUtc.ShouldBe(saved.OutdatedAtUtc);
        captured.ShouldNotBeNull();
        captured.TournamentId.ShouldBe(tournamentId);
        captured.Report.ShouldBe(FinalsReport.Bracket);
    }

    [Theory(DisplayName = "HandleAsync should return 404 for a report with no saved copy")]
    [InlineData("finals-recap-sheet")]
    [InlineData("lane-slips")]
    public async Task HandleAsync_ShouldReturn404_WhenReportIsNeverSaved(string report)
    {
        // Arrange
        var handler = new Mock<Neba.Api.Messaging.ICommandHandler<SaveFinalsReportCommand, SavedFinalsReportDto>>(MockBehavior.Strict);
        var endpoint = Factory.Create<SaveFinalsReportEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(Request(report), TestContext.Current.CancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    public static TheoryData<ErrorType, int> Failures => new()
    {
        { ErrorType.NotFound, 404 },
        { ErrorType.Conflict, 409 },
        { ErrorType.Unexpected, 500 },
    };

    [Theory(DisplayName = "HandleAsync should answer each kind of error with its status")]
    [MemberData(nameof(Failures))]
    public async Task HandleAsync_ShouldMapErrors(ErrorType type, int status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var error = Error.Custom((int)type, "Some.Code", "Why.");
        var endpoint = Factory.Create<SaveFinalsReportEndpoint>(HandlerReturning(error, ct).Object);

        // Act
        await endpoint.HandleAsync(Request(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(status);
    }
}