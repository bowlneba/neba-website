using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.MakePrizeList;
using Neba.Api.Features.Tournaments.PrizeListReports;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.MakePrizeList;

[IntegrationTest]
[Component("Tournaments")]
public sealed class MakePrizeListCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly FusionCache _cache = new(new FusionCacheOptions());

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
    }

    [Fact(DisplayName = "HandleAsync should give the writer's answer")]
    public async Task HandleAsync_ShouldReturnTheWritersError()
    {
        // Arrange
        var id = TournamentId.New();
        await using var db = fixture.CreateDbContext();
        var held = new Mock<IDisposable>(MockBehavior.Strict);
        held.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync(
                PrizeListLock.Key(id), TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken))
            .ReturnsAsync(held.Object);
        var storage = new Mock<IFileStorageService>(MockBehavior.Strict);
        var reader = new PrizeListReader(
            db,
            new QualifyingFieldReader(db),
            new FinalsCutReader(db),
            new BowlerTitlesReader(db),
            new TournamentEntryCountReader(db),
            new FinalsMatchPlayReader(db));
        var heading = new ReportHeadingReader(
            db, storage.Object, new Mock<IImageResizer>(MockBehavior.Strict).Object, _cache,
            NullLogger<ReportHeadingReader>.Instance);
        var writer = new PrizeListWriter(
            db, reader, heading, storage.Object, locks.Object,
            new Mock<IBackgroundJobScheduler>(MockBehavior.Strict).Object, _cache, TimeProvider.System);

        // Act
        var result = await new MakePrizeListCommandHandler(writer)
            .HandleAsync(new() { TournamentId = id }, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.NotFound);
    }
}
