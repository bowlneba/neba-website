using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Features.Tournaments.SaveFinalsReport;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.SaveFinalsReport;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SaveFinalsReportCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly FusionCache _cache = new(new FusionCacheOptions());

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
    }

    [Fact(DisplayName = "A save the writer refuses should give its error")]
    public async Task HandleAsync_ShouldReturnTheWritersError()
    {
        // Arrange
        var tournament = await SeedAsync(TournamentStatus.Scheduled);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.ReportNotCompleted);
    }

    [Fact(DisplayName = "A save should answer with the copy's ID, time and any mark made while it was being made")]
    public async Task HandleAsync_ShouldDescribeTheSavedCopy()
    {
        // Arrange
        var tournament = await SeedAsync(TournamentStatus.Completed);
        await HandleAsync(tournament.Id);
        var marked = new DateTimeOffset(2026, 7, 12, 1, 0, 0, TimeSpan.Zero);

        // Act
        var result = await HandleAsync(tournament.Id, whileUploading: async () =>
        {
            await using var context = fixture.CreateDbContext();
            var artifact = await context.TournamentArtifacts.SingleAsync(TestContext.Current.CancellationToken);
            artifact.MarkOutdated(marked);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        // Assert
        await using var read = fixture.CreateDbContext();
        var saved = await read.TournamentArtifacts.SingleAsync(TestContext.Current.CancellationToken);
        result.Value.ArtifactId.ShouldBe(saved.Id.ToString());
        result.Value.SavedAtUtc.ShouldBe(saved.AddedAtUtc, TimeSpan.FromMilliseconds(1));
        result.Value.OutdatedAtUtc.ShouldBe(marked);
    }

    private async Task<ErrorOr.ErrorOr<SavedFinalsReportDto>> HandleAsync(
        TournamentId id, Func<Task>? whileUploading = null)
    {
        await using var context = fixture.CreateDbContext();

        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        var held = new Mock<IDisposable>(MockBehavior.Strict);
        held.Setup(h => h.Dispose());
        locks.Setup(l => l.TryAcquireAsync(
                SavedReportWriter.LockKey(id, FinalsReport.CutSheet),
                TimeSpan.FromSeconds(30),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(held.Object);

        var storage = new Mock<IFileStorageService>(MockBehavior.Strict);
        storage.Setup(s => s.UploadFileAsync(
                TournamentArtifactFiles.Container,
                It.IsAny<string>(),
                It.IsAny<Stream>(),
                "application/pdf",
                It.IsAny<IDictionary<string, string>>(),
                It.IsAny<CancellationToken>()))
            .Returns(() => whileUploading?.Invoke() ?? Task.CompletedTask);

        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.Enqueue(It.IsAny<DeleteStoredFilesJob>())).Returns("job");

        var builder = new FinalsReportBuilder(
            new QualifyingFieldReader(context),
            new FinalsMatchPlayReader(context),
            new FinalsCutReader(context),
            new ReportHeadingReader(
                context,
                storage.Object,
                new Mock<IImageResizer>(MockBehavior.Strict).Object,
                _cache,
                NullLogger<ReportHeadingReader>.Instance),
            TimeProvider.System);
        var writer = new SavedReportWriter(
            context, builder, storage.Object, locks.Object, scheduler.Object, _cache, TimeProvider.System);

        return await new SaveFinalsReportCommandHandler(writer).HandleAsync(
            new() { TournamentId = id, Report = FinalsReport.CutSheet }, TestContext.Current.CancellationToken);
    }

    private async Task<Tournament> SeedAsync(TournamentStatus status)
    {
        var date = new DateOnly(2026, 7, 11);
        var season = SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));
        var tournament = TournamentFactory.Create(
            startDate: date,
            endDate: date,
            seasonId: season.Id,
            squads: [SquadFactory.Create(bowlingDateTime: new DateTimeOffset(2026, 7, 11, 13, 0, 0, TimeSpan.Zero))],
            status: status,
            gamesPerSquad: 1,
            squadCutRatio: 5m,
            finalsRatio: 5m);
        var bowler = BowlerFactory.Create(legacyId: 1);
        await using var context = fixture.CreateDbContext();
        context.AddRange(
            season, tournament, bowler, SquadScoreFactory.Create(tournament.Squads.Single().Id, bowler.Id, 1, 200));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }
}