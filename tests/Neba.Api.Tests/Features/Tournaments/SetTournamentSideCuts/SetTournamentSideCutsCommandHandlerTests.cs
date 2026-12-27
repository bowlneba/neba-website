using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SetTournamentSideCuts;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SetTournamentSideCuts;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SetTournamentSideCutsCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly SideCut Women = SideCutFactory.Women();
    private static readonly SideCut Senior = SideCutFactory.Senior();
    private static readonly SideCut Retired = SideCutFactory.Create(name: "Retired", active: false);

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<TournamentId> SeedAsync(CancellationToken ct)
    {
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate, endDate: season.StartDate, seasonId: season.Id);
        await using var db = fixture.CreateDbContext();
        db.SideCuts.AddRange(Women, Senior, Retired);
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(ct);
        return tournament.Id;
    }

    private async Task<ErrorOr<Updated>> HandleAsync(TournamentId id, params TournamentSideCutSetting[] settings)
    {
        var held = new Mock<IDisposable>(MockBehavior.Strict);
        held.Setup(h => h.Dispose());
        return await SaveAsync(id, held.Object, settings);
    }

    private async Task<ErrorOr<Updated>> SaveAsync(
        TournamentId id, IDisposable? held, params TournamentSideCutSetting[] settings)
    {
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync(
                $"tournament-side-cuts:{id}", TimeSpan.FromSeconds(10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(held);
        await using var db = fixture.CreateDbContext();
        return await new SetTournamentSideCutsCommandHandler(db, locks.Object).HandleAsync(
            new SetTournamentSideCutsCommand { TournamentId = id, SideCuts = settings },
            TestContext.Current.CancellationToken);
    }

    private async Task<List<(SideCutId, int, int)>> SavedAsync(TournamentId id)
    {
        await using var db = fixture.CreateDbContext();
        var rows = await db.Tournaments.AsNoTracking()
            .Where(t => t.Id == id)
            .SelectMany(t => t.SideCuts)
            .OrderBy(s => s.Priority)
            .ToListAsync(TestContext.Current.CancellationToken);
        return [.. rows.Select(s => (s.SideCutId, s.Priority, s.Ratio))];
    }

    [Fact(DisplayName = "HandleAsync saves, changes and removes side cuts")]
    public async Task HandleAsync_ShouldReplaceTheSavedSet()
    {
        // Arrange
        var id = await SeedAsync(TestContext.Current.CancellationToken);
        await HandleAsync(id, new(Women.Id, 1, 7), new(Senior.Id, 2, 7));

        // Act
        var result = await HandleAsync(id, new TournamentSideCutSetting(Senior.Id, 1, 5));

        // Assert
        result.IsError.ShouldBeFalse();
        (await SavedAsync(id)).ShouldBe([(Senior.Id, 1, 5)]);
    }

    [Fact(DisplayName = "HandleAsync saves nothing while another save holds the tournament")]
    public async Task HandleAsync_ShouldReturnBusy_WhenTheLockIsHeld()
    {
        // Arrange
        var id = await SeedAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await SaveAsync(id, held: null, new TournamentSideCutSetting(Women.Id, 1, 7));

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.SideCutsBusy);
        (await SavedAsync(id)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync refuses an inactive side cut")]
    public async Task HandleAsync_ShouldRefuseInactiveSideCut()
    {
        // Arrange
        var id = await SeedAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await HandleAsync(id, new TournamentSideCutSetting(Retired.Id, 1, 7));

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.SideCutUnknown);
        (await SavedAsync(id)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync returns the aggregate's refusal")]
    public async Task HandleAsync_ShouldReturnDomainError()
    {
        // Arrange
        var id = await SeedAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await HandleAsync(id, new(Women.Id, 1, 7), new(Senior.Id, 1, 6));

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.CombinedSideCutRatiosDiffer);
    }

    [Fact(DisplayName = "HandleAsync returns not found for an unknown tournament")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }
}