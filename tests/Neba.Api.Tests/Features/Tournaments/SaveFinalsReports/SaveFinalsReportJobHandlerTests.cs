using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Features.Tournaments.SaveFinalsReports;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.SaveFinalsReports;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SaveFinalsReportJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly FusionCache _cache = new(new FusionCacheOptions());
    private readonly List<DiscordAlert> _alerts = [];
    private readonly FakeLogger<SaveFinalsReportJobHandler> _logger = new();
    private int _failedSends;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
    }

    [Fact(DisplayName = "A report that is not final should send one alert a day, with no bowler's name or birth date")]
    public async Task ExecuteAsync_ShouldAlertOnce_WhenNotFinal()
    {
        // Arrange
        var tournament = await SeedAsync();

        // Act
        await ExecuteAsync(tournament.Id, "bracket");
        await ExecuteAsync(tournament.Id, "bracket");

        // Assert
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe("Match Play Bracket not saved");
        alert.Body.ShouldStartWith("Match play has not come over.");
        alert.Metadata!.Keys.ShouldBe(["TournamentId"]);
        var told = alert.Body + string.Join(' ', _logger.Collector.GetSnapshot().Select(r => r.Message));
        told.ShouldNotContain("Sampleton");
        told.ShouldNotContain("1960");
    }

    [Fact(DisplayName = "A tournament that no longer exists should be left alone")]
    public async Task ExecuteAsync_ShouldDoNothing_WhenTournamentGone()
    {
        // Arrange

        // Act
        await ExecuteAsync(TournamentId.New(), "cut-sheet");

        // Assert
        _alerts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A lock that cannot be had should fail the job so it is tried again")]
    public async Task ExecuteAsync_ShouldThrow_WhenLockHeld()
    {
        // Arrange

        // Act
        var execute = () => ExecuteAsync(TournamentId.New(), "cut-sheet", locked: true);

        // Assert
        await execute.ShouldThrowAsync<InvalidOperationException>();
    }

    [Fact(DisplayName = "A report not saved should log one warning with the report and the reason")]
    public async Task ExecuteAsync_ShouldLogWhy_WhenNotSaved()
    {
        // Arrange
        var tournament = await SeedAsync();

        // Act
        await ExecuteAsync(tournament.Id, "bracket");

        // Assert
        var log = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        log.Level.ShouldBe(LogLevel.Warning);
        log.Message.ShouldContain("bracket");
        log.Message.ShouldContain(TournamentErrors.MatchPlayNotComeOver.Code);
    }

    [Fact(DisplayName = "A tournament reopened since the job was queued should send no alert")]
    public async Task ExecuteAsync_ShouldNotAlert_WhenTournamentReopened()
    {
        // Arrange
        var tournament = await SeedAsync(TournamentStatus.Scheduled);

        // Act
        await ExecuteAsync(tournament.Id, "cut-sheet");

        // Assert
        _alerts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "An alert that fails to send should be sent when the job is tried again")]
    public async Task ExecuteAsync_ShouldAlertOnRetry_WhenSendingFails()
    {
        // Arrange
        var tournament = await SeedAsync();
        _failedSends = 1;
        var first = () => ExecuteAsync(tournament.Id, "bracket");
        await first.ShouldThrowAsync<Exception>();

        // Act
        await ExecuteAsync(tournament.Id, "bracket");

        // Assert
        _alerts.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A job naming no known report should fail")]
    public async Task ExecuteAsync_ShouldThrow_WhenReportIsUnknown()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var execute = () => ExecuteAsync(id, "lane-slips");

        // Assert
        await execute.ShouldThrowAsync<InvalidOperationException>();
    }

    private async Task ExecuteAsync(TournamentId id, string report, bool locked = false)
    {
        await using var context = fixture.CreateDbContext();
        var held = new Mock<IDisposable>(MockBehavior.Strict);
        held.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(locked ? null : held.Object);
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns((DiscordAlert alert, CancellationToken _) =>
            {
                if (_failedSends > 0)
                {
                    _failedSends--;
                    throw new HttpRequestException("Discord is away.");
                }

                _alerts.Add(alert);

                return Task.CompletedTask;
            });

        // Nothing here gets as far as making a file, so storage and the scheduler are never touched.
        var storage = new Mock<IFileStorageService>(MockBehavior.Strict).Object;
        var builder = new FinalsReportBuilder(
            new QualifyingFieldReader(context),
            new FinalsMatchPlayReader(context),
            new FinalsCutReader(context),
            new ReportHeadingReader(
                context,
                storage,
                new Mock<IImageResizer>(MockBehavior.Strict).Object,
                _cache,
                new FakeLogger<ReportHeadingReader>()),
            TimeProvider.System);
        var writer = new SavedReportWriter(
            context,
            builder,
            storage,
            locks.Object,
            new Mock<IBackgroundJobScheduler>(MockBehavior.Strict).Object,
            _cache,
            TimeProvider.System);

        await new SaveFinalsReportJobHandler(writer, notifier.Object, _cache, _logger).ExecuteAsync(
            new SaveFinalsReportJob { TournamentId = id, Report = report }, TestContext.Current.CancellationToken);
    }

    private async Task<Tournament> SeedAsync(TournamentStatus? status = null)
    {
        var date = new DateOnly(2026, 7, 11);
        var season = SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));
        var tournament = TournamentFactory.Create(
            startDate: date,
            endDate: date,
            seasonId: season.Id,
            squads: [SquadFactory.Create(bowlingDateTime: new DateTimeOffset(2026, 7, 11, 13, 0, 0, TimeSpan.Zero))],
            status: status ?? TournamentStatus.Completed,
            gamesPerSquad: 1,
            squadCutRatio: 5m,
            finalsRatio: 5m);
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Al", lastName: "Sampleton"),
            legacyId: 1,
            dateOfBirth: new DateOnly(1960, 1, 1));
        await using var context = fixture.CreateDbContext();
        context.AddRange(
            season, tournament, bowler, SquadScoreFactory.Create(tournament.Squads.Single().Id, bowler.Id, 1, 200));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }
}