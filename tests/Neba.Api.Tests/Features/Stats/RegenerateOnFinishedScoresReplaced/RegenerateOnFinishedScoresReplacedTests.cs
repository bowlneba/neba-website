using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.FeatureManagement;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Stats;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Stats.Domain;
using Neba.Api.Features.Stats.RegenerateOnFinishedScoresReplaced;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Stats;

[IntegrationTest]
[Component("Stats")]
public sealed class RegenerateOnFinishedScoresReplacedTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly List<IDomainEvent> _published = [];
    private ServiceProvider _serviceProvider = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var services = new ServiceCollection();
        services.AddFusionCache();
        _serviceProvider = services.BuildServiceProvider();
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task<Tournament> AddTournamentAsync(bool finished)
    {
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create(startDate: new(2026, 1, 1), endDate: new(2026, 12, 31));
        var tournament = TournamentFactory.Create(
            seasonId: season.Id, status: finished ? TournamentStatus.Completed : TournamentStatus.Scheduled);
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return tournament;
    }

    private RegenerateOnFinishedScoresReplaced CreateHandler(bool flagOn)
    {
        var features = new Mock<IFeatureManager>(MockBehavior.Strict);
        features
            .Setup(f => f.IsEnabledAsync(It.IsAny<string>()))
            .ReturnsAsync((string name) => flagOn && name == "StatsFromWebsite_Qualifying");

        var software = new Mock<ISoftwareStatsSource>(MockBehavior.Strict);
        software
            .Setup(s => s.ReadAsync(It.IsAny<Season>(), It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SoftwareStats(
                [], [], [], new Dictionary<(BowlerId, TournamentId), int?>(), [], [], [],
                new Dictionary<BowlerId, int>(), new HashSet<BowlerId>(), 0));

        var handle = new Mock<IDisposable>(MockBehavior.Strict);
        handle.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(handle.Object);

        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        publisher.Setup(p => p.Publish(It.IsAny<IDomainEvent>())).Callback<IDomainEvent>(_published.Add);

        var regenerator = new SeasonStatsRegenerator(
            _dbContext,
            new SeasonStatsBuilder(_dbContext, software.Object),
            features.Object,
            locks.Object,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            publisher.Object,
            new Mock<IManualInterventionNotifier>(MockBehavior.Strict).Object,
            NullLogger<SeasonStatsRegenerator>.Instance);

        return new RegenerateOnFinishedScoresReplaced(_dbContext, features.Object, regenerator);
    }

    [Theory(DisplayName = "HandleAsync should work the season out again only for a finished tournament with the flag on")]
    [InlineData(true, true, 1, TestDisplayName = "Flag on, finished")]
    [InlineData(true, false, 0, TestDisplayName = "Flag on, not finished")]
    [InlineData(false, true, 0, TestDisplayName = "Flag off")]
    public async Task HandleAsync_ShouldRegenerate_OnlyWhenFinishedAndFlagOn(bool flagOn, bool finished, int runs)
    {
        // Arrange
        var tournament = await AddTournamentAsync(finished);
        var handler = CreateHandler(flagOn);

        // Act
        await handler.HandleAsync(
            new FinishedScoresReplaced { TournamentId = tournament.Id }, TestContext.Current.CancellationToken);

        // Assert
        _published.OfType<SeasonStatsGenerated>().Count().ShouldBe(runs);
    }
}
