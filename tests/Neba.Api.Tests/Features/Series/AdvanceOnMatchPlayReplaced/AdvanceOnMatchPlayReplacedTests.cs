using Neba.Api.Database;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

using Handler = Neba.Api.Features.Series.AdvanceOnMatchPlayReplaced.AdvanceOnMatchPlayReplaced;
using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Tests.Features.Series.AdvanceOnMatchPlayReplaced;

[IntegrationTest]
[Component("Series")]
public sealed class AdvanceOnMatchPlayReplacedTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly AdvancementRunHarness _harness = new(fixture);

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _harness.DisposeAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task<(AdvancementScenario Scenario, AdvancementFactsScript Script)> SeedAsync()
    {
        var scenario = await AdvancementRunSeed.SeedAsync(_dbContext, TestContext.Current.CancellationToken);

        return (scenario, new AdvancementFactsScript(scenario));
    }

    private static Task HandleAsync(AdvancementRun run, TournamentId tournamentId)
        => new Handler(run.Run).HandleAsync(
            new PlacementMatchPlayReplaced { TournamentId = tournamentId }, TestContext.Current.CancellationToken);

    private Task<SeriesAggregate> StoredAsync(AdvancementScenario scenario)
        => _harness.StoredAsync(scenario.SeriesId, TestContext.Current.CancellationToken);

    // Every Stage is Computed, and the Survivor Stage resolved to the scenario's squad.
    private async Task<(AdvancementScenario Scenario, AdvancementFactsScript Script)> SeedComputedAsync()
    {
        var (scenario, script) = await SeedAsync();
        await AdvancementJobSupport.AdvanceAsync(_harness, scenario, script, scenario.Qualifier, TestContext.Current.CancellationToken);

        var stored = await StoredAsync(scenario);
        stored.Stages.ShouldAllBe(stage => stage.Status == StageStatus.Computed);
        AdvancementJobSupport.StageOf(stored, 2).SquadDesignation!.SquadId.ShouldBe(scenario.SquadId);

        return (scenario, script);
    }

    [Fact(DisplayName = "HandleAsync should advance when the match play belongs to the Placement tournament")]
    public async Task HandleAsync_ShouldAdvance_ForPlacementTournamentMatchPlay()
    {
        // Arrange
        var (scenario, script) = await SeedComputedAsync();
        var before = await StoredAsync(scenario);
        script.PlacementPlaces = [script.PlacementPlaces[1], script.PlacementPlaces[0], .. script.PlacementPlaces.Skip(2)];
        var run = _harness.CreateRun(FactsReaderDoubles.Reading(script.Build));

        // Act
        await HandleAsync(run, scenario.Placement.Id);

        // Assert
        run.Saves.Saves.ShouldBe(1);
        (await StoredAsync(scenario)).Version.ShouldBeGreaterThan(before.Version);
    }

    [Fact(DisplayName = "HandleAsync should write nothing when the tournament is not the Placement Stage's")]
    public async Task HandleAsync_ShouldWriteNothing_ForAnotherStagesTournament()
    {
        // Arrange
        var (scenario, script) = await SeedComputedAsync();
        var before = await StoredAsync(scenario);
        var run = _harness.CreateRun(FactsReaderDoubles.Reading(script.Build), cache: SeriesCache.Untouched());

        // Act
        await HandleAsync(run, scenario.Survivor.Id);

        // Assert
        run.Saves.Saves.ShouldBe(0);
        (await StoredAsync(scenario)).Version.ShouldBe(before.Version);
        run.Db.ChangeTracker.Entries().ShouldBeEmpty(); // the Series was never loaded
    }

#nullable disable
    [Fact(DisplayName = "HandleAsync should throw ArgumentNullException when the event is null")]
    public async Task HandleAsync_ShouldThrowArgumentNullException_WhenEventIsNull()
    {
        // Arrange
        var run = _harness.CreateRun(FactsReaderDoubles.Untouched(), KeyedLockDoubles.Untouched(), SeriesCache.Untouched());

        // Act
        Task Act() => new Handler(run.Run).HandleAsync(null, TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentNullException>(Act);
    }
#nullable enable
}