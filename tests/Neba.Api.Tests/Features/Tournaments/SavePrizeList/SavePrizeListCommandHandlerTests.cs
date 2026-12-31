using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SavePrizeList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.SavePrizeList;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SavePrizeListCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 10, 4);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season = SeasonFactory.Create(startDate: new(2026, 1, 1), endDate: new(2026, 12, 31));
    private readonly FusionCache _cache = new(new FusionCacheOptions());
    private readonly Mock<IKeyedLockProvider> _locks = new(MockBehavior.Strict);
    private readonly Mock<IDisposable> _lock = new(MockBehavior.Strict);

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private PrizeListReader CreateReader()
    {
        var db = fixture.CreateDbContext();

        return new PrizeListReader(
            db,
            new QualifyingFieldReader(db),
            new FinalsCutReader(db),
            new BowlerTitlesReader(db),
            new TournamentEntryCountReader(db),
            new FinalsMatchPlayReader(db));
    }

    private async Task<Bowler> AddBowlerAsync(string lastName, DateOnly? born = null, string? usbcId = null)
    {
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(lastName: lastName), dateOfBirth: born ?? new DateOnly(1980, 1, 1), usbcId: usbcId);
        _dbContext.Add(bowler);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    // Each bowler's place is their position in the list, and their two games are the given score and score + 10.
    private async Task<Tournament> AddTournamentAsync(
        IReadOnlyList<(Bowler Bowler, int Score, decimal Prize)> field,
        TournamentType? type = null,
        DateOnly? date = null,
        decimal entryFee = 100m,
        IReadOnlyList<Bowler>? finalists = null)
    {
        var ct = TestContext.Current.CancellationToken;
        var day = date ?? Day;
        var tournament = TournamentFactory.Create(
            tournamentType: type, startDate: day, endDate: day, seasonId: _season.Id, entryFee: entryFee);
        tournament.AddSquad(new DateTimeOffset(day, new TimeOnly(15, 0), TimeSpan.Zero)).IsError.ShouldBeFalse();
        tournament.CompleteTournament(entryCount: 100).IsError.ShouldBeFalse();
        for (var i = 0; i < field.Count; i++)
        {
            tournament.AddResult(field[i].Bowler.Id, i + 1, field[i].Prize, 10).IsError.ShouldBeFalse();
        }

        tournament.MarkResultsRecorded(SidePrizeFactsFactory.ValidResultsRecordedAt).IsError.ShouldBeFalse();
        var seed = 1;
        foreach (var finalist in finalists ?? [])
        {
            tournament.PutFinalist(new(finalist.Id, seed++)).IsError.ShouldBeFalse();
        }

        _dbContext.Add(tournament);
        var squadId = tournament.Squads.Single().Id;
        foreach (var (bowler, score, _) in field)
        {
            _dbContext.AddRange(
                SquadScoreFactory.Create(squadId, bowler.Id, 1, score),
                SquadScoreFactory.Create(squadId, bowler.Id, 2, score + 10));
        }

        await _dbContext.SaveChangesAsync(ct);

        return tournament;
    }

    private async Task<ErrorOr<Updated>> HandleAsync(SavePrizeListCommand command, bool locked = true)
    {
        _lock.Setup(held => held.Dispose());
        _locks
            .Setup(l => l.TryAcquireAsync(
                PrizeListLock.Key(command.TournamentId), TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken))
            .ReturnsAsync(locked ? _lock.Object : null);
        await using var db = fixture.CreateDbContext();

        return await new SavePrizeListCommandHandler(db, CreateReader(), _locks.Object, _cache, TimeProvider.System)
            .HandleAsync(command, TestContext.Current.CancellationToken);
    }

    private async Task<TournamentPrizeList?> SavedListAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.TournamentPrizeLists
            .AsNoTracking()
            .Include(l => l.SidePrizes)
            .SingleOrDefaultAsync(TestContext.Current.CancellationToken);
    }

    private async Task<bool> IsScholarshipAsync(TournamentId id, BowlerId bowlerId)
    {
        await using var db = fixture.CreateDbContext();

        return await db.Tournaments
            .Where(t => t.Id == id)
            .SelectMany(t => t.Results.Where(r => r.BowlerId == bowlerId))
            .Select(r => r.IsScholarship)
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "HandleAsync should refuse when another save holds the lock")]
    public async Task HandleAsync_ShouldReturnBusy_WhenLockIsHeld()
    {
        // Arrange
        var command = SavePrizeListCommandFactory.Create();

        // Act
        var result = await HandleAsync(command, locked: false);

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.Busy);
    }

    [Fact(DisplayName = "HandleAsync should give not found for an unknown tournament")]
    public async Task HandleAsync_ShouldGiveNotFound()
    {
        // Arrange
        var command = SavePrizeListCommandFactory.Create();

        // Act
        var result = await HandleAsync(command);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync should create the list, then replace it, and release the lock")]
    public async Task HandleAsync_ShouldCreateThenReplace()
    {
        // Arrange
        var bowler = await AddBowlerAsync("Solo");
        var tournament = await AddTournamentAsync([(bowler, 250, 500m)]);
        await HandleAsync(SavePrizeListCommandFactory.Create(
            tournament.Id, [SidePrizeDefinitionFactory.Create(bowlerId: bowler.Id)]));

        // Act
        var result = await HandleAsync(SavePrizeListCommandFactory.Create(
            tournament.Id, [SidePrizeDefinitionFactory.HighSideCut(bowler.Id)], highSideCutTotal: 75m));

        // Assert
        result.IsError.ShouldBeFalse();
        var list = (await SavedListAsync()).ShouldNotBeNull();
        list.HighSideCutTotal.ShouldBe(75m);
        list.SidePrizes.ShouldHaveSingleItem().Kind.ShouldBe(SidePrizeKind.HighSideCut);
        _lock.Verify(held => held.Dispose(), Times.Exactly(2));
    }

    [Fact(DisplayName = "HandleAsync should tick the changed place prizes")]
    public async Task HandleAsync_ShouldSetScholarships()
    {
        // Arrange
        var youth = await AddBowlerAsync("Youth", born: new DateOnly(2012, 1, 1));
        var tournament = await AddTournamentAsync([(youth, 250, 500m)]);

        // Act
        var result = await HandleAsync(SavePrizeListCommandFactory.Create(
            tournament.Id, [], placeMarks: [new(youth.Id, true)]));

        // Assert
        result.IsError.ShouldBeFalse();
        (await IsScholarshipAsync(tournament.Id, youth.Id)).ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync should save nothing when a tick is refused")]
    public async Task HandleAsync_ShouldSaveNothing_WhenAMarkIsRefused()
    {
        // Arrange
        var adult = await AddBowlerAsync("Adult");
        var tournament = await AddTournamentAsync([(adult, 250, 500m)]);

        // Act
        var result = await HandleAsync(SavePrizeListCommandFactory.Create(
            tournament.Id, [SidePrizeDefinitionFactory.Create(bowlerId: adult.Id)], placeMarks: [new(adult.Id, true)]));

        // Assert
        result.FirstError.ShouldBe(TournamentResultErrors.ScholarshipNotAllowed);
        (await SavedListAsync()).ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should save nothing when a prize breaks a rule")]
    public async Task HandleAsync_ShouldSaveNothing_WhenAPrizeIsRefused()
    {
        // Arrange
        var bowler = await AddBowlerAsync("Solo");
        var stranger = await AddBowlerAsync("Stranger");
        var tournament = await AddTournamentAsync([(bowler, 250, 500m)]);

        // Act
        var result = await HandleAsync(SavePrizeListCommandFactory.Create(
            tournament.Id, [SidePrizeDefinitionFactory.Create(bowlerId: stranger.Id)]));

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.NotInTournament);
        (await SavedListAsync()).ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should clear the season's stats when only a side prize changes")]
    public async Task HandleAsync_ShouldClearSeasonStats_WithoutPlaceMarks()
    {
        // Arrange
        var youth = await AddBowlerAsync("Youth", born: new DateOnly(2012, 1, 1));
        var tournament = await AddTournamentAsync([(youth, 250, 500m)]);
        await _cache.SetAsync(
            "season-stats", 1, tags: [CacheDescriptors.Stats.SeasonTag(_season.Id)],
            token: TestContext.Current.CancellationToken);

        // Act
        var result = await HandleAsync(SavePrizeListCommandFactory.Create(
            tournament.Id, [SidePrizeDefinitionFactory.HighSideCut(youth.Id, isScholarship: true)], highSideCutTotal: 50m));

        // Assert
        result.IsError.ShouldBeFalse();
        (await _cache.TryGetAsync<int>("season-stats", token: TestContext.Current.CancellationToken))
            .HasValue.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should ask for a reload when a marked result is gone")]
    public async Task HandleAsync_ShouldReturnResultRemoved()
    {
        // Arrange
        var bowler = await AddBowlerAsync("Solo");
        var removed = await AddBowlerAsync("Removed", born: new DateOnly(2012, 1, 1));
        var tournament = await AddTournamentAsync([(bowler, 250, 500m)]);

        // Act
        var result = await HandleAsync(SavePrizeListCommandFactory.Create(
            tournament.Id, [], placeMarks: [new(removed.Id, true)]));

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.ResultRemoved);
        (await SavedListAsync()).ShouldBeNull();
    }
}