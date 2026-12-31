using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SetLineageAmounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SetLineageAmounts;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SetLineageAmountsCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season =
        SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task<Tournament> AddTournamentAsync(TournamentType? type = null)
    {
        var tournament = TournamentFactory.Create(
            tournamentType: type,
            startDate: new DateOnly(2026, 7, 11),
            endDate: new DateOnly(2026, 7, 11),
            seasonId: _season.Id,
            gamesPerSquad: 5);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task<ErrorOr<Updated>> HandleAsync(
        TournamentId id, decimal? rate = 3.50m, decimal? donation = 50m, int? finals = null, bool locked = true)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateDbContext();

        var held = new Mock<IDisposable>(MockBehavior.Strict);
        held.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync(LineageLock.Key(id), TimeSpan.FromSeconds(30), ct))
            .ReturnsAsync(locked ? held.Object : null);

        return await new SetLineageAmountsCommandHandler(
                db, new LineageReader(db, new FinalsCutReader(db), TimeProvider.System), locks.Object)
            .HandleAsync(
                new SetLineageAmountsCommand
                {
                    TournamentId = id,
                    LineageRate = rate,
                    TrophyDonation = donation,
                    TypedFinalsGames = finals
                },
                ct);
    }

    private async Task<List<TournamentLineage>> SavedAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.TournamentLineages.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "HandleAsync should save the amounts, then change the same row")]
    public async Task HandleAsync_ShouldSaveAmounts()
    {
        // Arrange
        var tournament = await AddTournamentAsync(TournamentType.Masters);
        (await HandleAsync(tournament.Id, finals: 14)).IsError.ShouldBeFalse();

        // Act
        var result = await HandleAsync(tournament.Id, rate: 4m, donation: null, finals: 16);

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = (await SavedAsync()).ShouldHaveSingleItem();
        saved.LineageRate.ShouldBe(4m);
        saved.TrophyDonation.ShouldBeNull();
        saved.TypedFinalsGames.ShouldBe(16);
    }

    [Fact(DisplayName = "HandleAsync should refuse when another save holds the lock")]
    public async Task HandleAsync_ShouldReturnBusy_WhenLockIsHeld()
    {
        // Arrange
        // Act
        var result = await HandleAsync(TournamentId.New(), locked: false);

        // Assert
        result.FirstError.ShouldBe(TournamentLineageErrors.Busy);
    }

    [Fact(DisplayName = "HandleAsync should save nothing for an amount out of range")]
    public async Task HandleAsync_ShouldSaveNothing_WhenAmountIsBad()
    {
        // Arrange
        var tournament = await AddTournamentAsync();

        // Act
        var result = await HandleAsync(tournament.Id, rate: 0m);

        // Assert
        result.FirstError.ShouldBe(TournamentLineageErrors.RateOutOfRange);
        (await SavedAsync()).ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should give not found for an unknown tournament")]
    public async Task HandleAsync_ShouldGiveNotFound()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.FirstError.Code.ShouldBe(TournamentErrors.TournamentNotFound(id).Code);
    }
}
