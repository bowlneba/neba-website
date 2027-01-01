using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EditTournament;
using Neba.Api.Features.Tournaments.EvictOilPatternRevealCache;
using Neba.Api.Features.Tournaments.GetTournament;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.Api.Storage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Storage;
using Neba.TestFactory.Tournaments;
using Neba.TestFactory.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.EditTournament;

[IntegrationTest]
[Component("Tournaments")]
public sealed class EditTournamentCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private ServiceProvider _serviceProvider = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        var services = new ServiceCollection();
        services.AddFusionCache()
            .WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromHours(1));
        _serviceProvider = services.BuildServiceProvider();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
        await _serviceProvider.DisposeAsync();
    }

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    // The lock's key is the tournament's, so any other key fails the test.
    private static IKeyedLockProvider Locks(bool granted = true)
    {
        var held = new Mock<IDisposable>(MockBehavior.Strict);
        held.Setup(l => l.Dispose());
        var mock = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        mock
            .Setup(l => l.TryAcquireAsync(
                It.Is<string>(key => key.StartsWith("side-prize-funds:", StringComparison.Ordinal)),
                TimeSpan.FromSeconds(30),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(granted ? held.Object : null);

        return mock.Object;
    }

    private EditTournamentCommandHandler CreateHandler(
        IBackgroundJobScheduler? backgroundJobScheduler = null,
        TimeProvider? timeProvider = null,
        AppDbContext? dbContext = null,
        IPermissionDenialReader? permissionDenialReader = null,
        IKeyedLockProvider? locks = null)
    {
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var scheduler = backgroundJobScheduler ?? new Mock<IBackgroundJobScheduler>(MockBehavior.Strict).Object;
        return new EditTournamentCommandHandler(
            dbContext ?? _dbContext,
            cache,
            scheduler,
            locks ?? Locks(),
            timeProvider ?? new FakeTimeProvider(Now),
            permissionDenialReader ?? DenialReader(denied: false),
            NullLogger<EditTournamentCommandHandler>.Instance);
    }

    private static IPermissionDenialReader DenialReader(bool denied, Action? onLookup = null)
    {
        var mock = new Mock<IPermissionDenialReader>(MockBehavior.Strict);
        mock
            .Setup(r => r.IsDeniedAsync(
                It.IsAny<Ulid>(),
                Neba.Api.Contracts.Security.Permissions.EditTournamentLogo,
                It.IsAny<CancellationToken>()))
            .Callback(() => onLookup?.Invoke())
            .ReturnsAsync(denied);
        return mock.Object;
    }

    private async Task<Season> SeedSeasonAsync(DateOnly startDate, DateOnly endDate, CancellationToken ct)
    {
        var season = SeasonFactory.Create(startDate: startDate, endDate: endDate);
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.SaveChangesAsync(ct);
        return season;
    }

    private async Task<Tournament> SeedTournamentAsync(Season season, CancellationToken ct)
    {
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        return tournament;
    }

    private static EditTournamentCommand ValidCommand(
        TournamentId tournamentId,
        string? name = null,
        TournamentType? tournamentType = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        bool? statsEligible = null,
        decimal? entryFee = null,
        decimal? nebaAddedMoney = null,
        CertificationNumber? bowlingCenterId = null,
        Uri? externalRegistrationUrl = null,
        StoredFile? logo = null,
        PatternLengthCategory? patternLengthCategory = null,
        PatternRatioCategory? patternRatioCategory = null,
        TournamentId? previousTournamentId = null,
        bool keepPatternCategories = false)
        => new()
        {
            TournamentId = tournamentId,
            Name = name ?? TournamentFactory.ValidName,
            TournamentType = tournamentType ?? TournamentFactory.ValidTournamentType,
            StartDate = startDate ?? TournamentFactory.ValidStartDate,
            EndDate = endDate ?? TournamentFactory.ValidEndDate,
            StatsEligible = statsEligible ?? true,
            EntryFee = entryFee ?? 100m,
            NebaAddedMoney = nebaAddedMoney ?? 0m,
            BowlingCenterId = bowlingCenterId,
            ExternalRegistrationUrl = externalRegistrationUrl,
            Logo = logo,
            CallerUserId = Ulid.NewUlid(),
            PatternLengthCategory = patternLengthCategory,
            PatternRatioCategory = patternRatioCategory,
            PreviousTournamentId = previousTournamentId,
            KeepPatternCategories = keepPatternCategories
        };

    [Theory(DisplayName = "HandleAsync keeps side cuts in step with a type change")]
    [InlineData("Doubles", true, 0, TestDisplayName = "To a team type deletes them")]
    [InlineData("Women", false, 2, TestDisplayName = "To another type brings its set")]
    public async Task HandleAsync_ShouldFollowTypeChange(string newType, bool deleted, int expectedCount)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), ct);
        SideCut[] sideCuts = [SideCutFactory.Women(), SideCutFactory.SuperSenior(), SideCutFactory.Senior()];
        await _dbContext.SideCuts.AddRangeAsync(sideCuts, ct);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate, endDate: season.StartDate, seasonId: season.Id);
        tournament.UseStartingSideCuts(sideCuts);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        // Act
        var result = await CreateHandler().HandleAsync(
            ValidCommand(tournament.Id, tournamentType: TournamentType.FromName(newType),
                startDate: season.StartDate, endDate: season.StartDate), ct);

        // Assert
        result.Value.SideCutsDeleted.ShouldBe(deleted);
        _dbContext.ChangeTracker.Clear();
        var saved = await _dbContext.Tournaments.AsNoTracking()
            .Where(t => t.Id == tournament.Id)
            .SelectMany(t => t.SideCuts)
            .ToListAsync(ct);
        saved.Count.ShouldBe(expectedCount);
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when the previous tournament is not found")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenPreviousTournamentNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var handler = CreateHandler();
        var command = ValidCommand(
            tournament.Id,
            startDate: season.StartDate,
            endDate: season.StartDate,
            previousTournamentId: TournamentId.New());

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        result.FirstError.Code.ShouldBe("Tournament.PreviousTournament.NotFound");
    }

    [Fact(DisplayName = "HandleAsync sets the previous tournament and clears it when the command omits it")]
    public async Task HandleAsync_ShouldSetThenClearPreviousTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), ct);
        var previous = TournamentFactory.Create(
            tournamentType: TournamentType.Singles,
            startDate: season.StartDate.AddYears(-1),
            endDate: season.StartDate.AddYears(-1),
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(previous, ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var handler = CreateHandler();

        // Act
        var set = await handler.HandleAsync(
            ValidCommand(tournament.Id, startDate: season.StartDate, endDate: season.StartDate, previousTournamentId: previous.Id), ct);
        _dbContext.ChangeTracker.Clear();
        var afterSet = (await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct)).PreviousTournamentId;
        var cleared = await handler.HandleAsync(
            ValidCommand(tournament.Id, startDate: season.StartDate, endDate: season.StartDate), ct);
        _dbContext.ChangeTracker.Clear();
        var afterClear = (await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct)).PreviousTournamentId;

        // Assert
        set.IsError.ShouldBeFalse();
        afterSet.ShouldBe(previous.Id);
        cleared.IsError.ShouldBeFalse();
        afterClear.ShouldBeNull();
    }

    private async Task<Tournament> SeedInSeasonAsync(
        Season season, DateOnly date, Tournament? previous, CancellationToken ct)
    {
        var tournament = TournamentFactory.Create(
            tournamentType: TournamentFactory.ValidTournamentType,
            startDate: date,
            endDate: date,
            seasonId: season.Id,
            previousTournament: previous is null
                ? null
                : PreviousTournamentFactsFactory.Create(previous.Id, previous.TournamentType, previous.EndDate));
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        return tournament;
    }

    [Fact(DisplayName = "HandleAsync keeps the previous tournament the edited tournament already follows")]
    public async Task HandleAsync_ShouldKeepPreviousTournament_WhenResavedWithTheSameOne()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var earlierSeason = await SeedSeasonAsync(new DateOnly(2023, 9, 1), new DateOnly(2024, 8, 31), ct);
        var season = await SeedSeasonAsync(new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), ct);
        var previous = await SeedInSeasonAsync(earlierSeason, earlierSeason.StartDate, null, ct);
        var tournament = await SeedInSeasonAsync(season, season.StartDate, previous, ct);
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate, previousTournamentId: previous.Id);

        // Act
        var result = await CreateHandler().HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        _dbContext.ChangeTracker.Clear();
        (await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct)).PreviousTournamentId.ShouldBe(previous.Id);
    }

    [Fact(DisplayName = "HandleAsync evicts the season lists of the old and the new previous tournament when the link changes")]
    public async Task HandleAsync_ShouldEvictPreviousTournamentSeasonLists_WhenLinkChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var oldSeason = await SeedSeasonAsync(new DateOnly(2022, 9, 1), new DateOnly(2023, 8, 31), ct);
        var newSeason = await SeedSeasonAsync(new DateOnly(2023, 9, 1), new DateOnly(2024, 8, 31), ct);
        var season = await SeedSeasonAsync(new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), ct);
        var oldPrevious = await SeedInSeasonAsync(oldSeason, oldSeason.StartDate, null, ct);
        var newPrevious = await SeedInSeasonAsync(newSeason, newSeason.StartDate, null, ct);
        var tournament = await SeedInSeasonAsync(season, season.StartDate, oldPrevious, ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("old-list", _ => Task.FromResult("stale"), tags: [$"neba:tournaments:{oldSeason.Id}"], token: ct);
        await cache.GetOrSetAsync("new-list", _ => Task.FromResult("stale"), tags: [$"neba:tournaments:{newSeason.Id}"], token: ct);
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate, previousTournamentId: newPrevious.Id);

        // Act
        var result = await CreateHandler().HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync("old-list", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
        (await cache.GetOrSetAsync("new-list", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "HandleAsync keeps the previous tournament's cached season list when the link does not change")]
    public async Task HandleAsync_ShouldKeepPreviousTournamentSeasonList_WhenLinkUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var earlierSeason = await SeedSeasonAsync(new DateOnly(2023, 9, 1), new DateOnly(2024, 8, 31), ct);
        var season = await SeedSeasonAsync(new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), ct);
        var previous = await SeedInSeasonAsync(earlierSeason, earlierSeason.StartDate, null, ct);
        var tournament = await SeedInSeasonAsync(season, season.StartDate, previous, ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("previous-list", _ => Task.FromResult("kept"), tags: [$"neba:tournaments:{earlierSeason.Id}"], token: ct);
        var command = ValidCommand(
            tournament.Id, name: "Renamed Tournament", startDate: season.StartDate, endDate: season.StartDate, previousTournamentId: previous.Id);

        // Act
        var result = await CreateHandler().HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync("previous-list", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("kept");
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when another tournament already follows the chosen previous tournament")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenPreviousTournamentAlreadyUsed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var earlierSeason = await SeedSeasonAsync(new DateOnly(2023, 9, 1), new DateOnly(2024, 8, 31), ct);
        var season = await SeedSeasonAsync(new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), ct);
        var previous = await SeedInSeasonAsync(earlierSeason, earlierSeason.StartDate, null, ct);
        await SeedInSeasonAsync(earlierSeason, earlierSeason.StartDate.AddMonths(2), previous, ct);
        var tournament = await SeedInSeasonAsync(season, season.StartDate, null, ct);
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate, previousTournamentId: previous.Id);

        // Act
        var result = await CreateHandler().HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        result.FirstError.Code.ShouldBe("Tournament.PreviousTournament.AlreadyUsed");
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when another request takes the previous tournament before the save")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenPreviousTournamentTakenDuringSave()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var earlierSeason = await SeedSeasonAsync(new DateOnly(2023, 9, 1), new DateOnly(2024, 8, 31), ct);
        var season = await SeedSeasonAsync(new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), ct);
        var previous = await SeedInSeasonAsync(earlierSeason, earlierSeason.StartDate, null, ct);
        var tournament = await SeedInSeasonAsync(season, season.StartDate, null, ct);

        // The competing request lands after the handler's check passes and before its save.
        var competing = new BeforeSaveInterceptor(async () =>
        {
            await using var other = fixture.CreateDbContext();
            await other.Tournaments.AddAsync(
                TournamentFactory.Create(
                    tournamentType: TournamentFactory.ValidTournamentType,
                    startDate: earlierSeason.StartDate.AddMonths(2),
                    endDate: earlierSeason.StartDate.AddMonths(2),
                    seasonId: earlierSeason.Id,
                    previousTournament: PreviousTournamentFactsFactory.Create(previous.Id, previous.TournamentType, previous.EndDate)),
                ct);
            await other.SaveChangesAsync(ct);
        });
        await using var racingContext = fixture.CreateDbContext(competing);
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate, previousTournamentId: previous.Id);

        // Act
        var result = await CreateHandler(dbContext: racingContext).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        result.FirstError.Code.ShouldBe("Tournament.PreviousTournament.AlreadyUsed");
    }

    [Fact(DisplayName = "Deleting a previous tournament sets its successor's link to null")]
    public async Task DeletingPreviousTournament_ShouldClearSuccessorLink()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), ct);
        var previous = TournamentFactory.Create(
            tournamentType: TournamentType.Singles,
            startDate: season.StartDate.AddYears(-1),
            endDate: season.StartDate.AddYears(-1),
            seasonId: season.Id);
        var successor = TournamentFactory.Create(
            tournamentType: TournamentType.Singles,
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id,
            previousTournament: PreviousTournamentFactsFactory.Create(
                id: previous.Id, tournamentType: TournamentType.Singles, endDate: previous.EndDate));
        await _dbContext.Tournaments.AddRangeAsync([previous, successor], ct);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        _dbContext.Tournaments.Remove(previous);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        // Assert
        var reloaded = await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == successor.Id, ct);
        reloaded.PreviousTournamentId.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync returns Tournament.NotFound when the tournament does not exist")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = CreateHandler();
        var command = ValidCommand(TournamentId.New());

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
        result.FirstError.Code.ShouldBe("Tournament.NotFound");
    }

    [Fact(DisplayName = "HandleAsync returns validation error when no season contains the submitted dates")]
    public async Task HandleAsync_ShouldReturnValidationError_WhenNoSeasonForDates()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, startDate: new DateOnly(2099, 1, 1), endDate: new DateOnly(2099, 1, 2));

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.NoSeasonForDates");
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when the bowling center is not found")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenBowlingCenterNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var handler = CreateHandler();
        var missingCertificationNumber = CertificationNumberFactory.Create("99999");
        var command = ValidCommand(
            tournament.Id,
            startDate: season.StartDate,
            endDate: season.StartDate,
            bowlingCenterId: missingCertificationNumber);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        result.FirstError.Code.ShouldBe("Tournament.BowlingCenterNotFound");
    }

    [Fact(DisplayName = "HandleAsync returns a validation error when the update fails")]
    public async Task HandleAsync_ShouldReturnValidationError_WhenUpdateFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, name: string.Empty, startDate: season.StartDate, endDate: season.StartDate);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Name.Required");
    }

    [Fact(DisplayName = "HandleAsync evicts the next tournament's cached reads, which show this tournament's name and winners")]
    public async Task HandleAsync_ShouldEvictSuccessorCache_WhenTournamentIsEdited()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2027, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var successor = TournamentFactory.Create(
            startDate: season.StartDate.AddYears(1),
            endDate: season.StartDate.AddYears(1),
            seasonId: season.Id,
            previousTournament: PreviousTournamentFactsFactory.Create(tournament.Id, tournament.TournamentType, tournament.EndDate));
        await _dbContext.Tournaments.AddAsync(successor, ct);
        await _dbContext.SaveChangesAsync(ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("successor-detail", _ => Task.FromResult("stale"), tags: [$"neba:tournaments:{successor.Id}"], token: ct);

        var command = ValidCommand(
            tournament.Id, name: "Renamed Tournament", startDate: season.StartDate, endDate: season.StartDate);

        // Act
        var result = await CreateHandler().HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync("successor-detail", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "HandleAsync persists updated fields when command is valid")]
    public async Task HandleAsync_ShouldPersistUpdatedFields_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var handler = CreateHandler();
        var command = ValidCommand(
            tournament.Id,
            name: "Updated Tournament Name",
            startDate: season.StartDate,
            endDate: season.StartDate,
            statsEligible: false,
            entryFee: 250m,
            nebaAddedMoney: 500m);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var persisted = await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct);
        persisted.Name.ShouldBe("Updated Tournament Name");
        persisted.StatsEligible.ShouldBeFalse();
        persisted.EntryFee.ShouldBe(250m);
        persisted.NebaAddedMoney.ShouldBe(500m);
    }

    [Fact(DisplayName = "HandleAsync persists a newly assigned bowling center when command is valid")]
    public async Task HandleAsync_ShouldPersistBowlingCenter_WhenAssigningExistingCenter()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var bowlingCenter = BowlingCenterFactory.Create();
        await _dbContext.BowlingCenters.AddAsync(bowlingCenter, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = ValidCommand(
            tournament.Id,
            startDate: season.StartDate,
            endDate: season.StartDate,
            bowlingCenterId: bowlingCenter.CertificationNumber);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var persisted = await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct);
        persisted.BowlingCenterId.ShouldBe(bowlingCenter.CertificationNumber);
    }

    [Fact(DisplayName = "HandleAsync re-derives the season when the submitted dates fall in a different season")]
    public async Task HandleAsync_ShouldRederiveSeason_WhenDatesFallInDifferentSeason()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var originalSeason = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 6, 30), ct);
        var newSeason = await SeedSeasonAsync(new DateOnly(2025, 7, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(originalSeason, ct);
        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, startDate: newSeason.StartDate, endDate: newSeason.StartDate);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var persisted = await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct);
        persisted.SeasonId.ShouldBe(newSeason.Id);
    }

    [Fact(DisplayName = "HandleAsync invalidates the tournament and previous season cache tags when command is valid")]
    public async Task HandleAsync_ShouldInvalidateTournamentAndSeasonCacheTags_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();

        var tournamentCacheKey = $"neba:tournaments:{tournament.Id}:detail";
        var tournamentCacheTag = $"neba:tournaments:{tournament.Id}";
        var seasonCacheKey = $"neba:tournaments:{season.Id}:list";
        var seasonCacheTag = $"neba:tournaments:{season.Id}";

        await cache.GetOrSetAsync(tournamentCacheKey, _ => Task.FromResult("cached-detail"), tags: [tournamentCacheTag], token: ct);
        await cache.GetOrSetAsync(seasonCacheKey, _ => Task.FromResult("cached-list"), tags: [seasonCacheTag], token: ct);

        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, name: "Cache Invalidation Tournament", startDate: season.StartDate, endDate: season.StartDate);

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var detailAfterEdit = await cache.GetOrSetAsync(tournamentCacheKey, _ => Task.FromResult("fresh-detail"), token: ct);
        detailAfterEdit.ShouldBe("fresh-detail");
        var listAfterEdit = await cache.GetOrSetAsync(seasonCacheKey, _ => Task.FromResult("fresh-list"), token: ct);
        listAfterEdit.ShouldBe("fresh-list");
    }

    [Fact(DisplayName = "HandleAsync evicts the Series caches when the tournament is edited")]
    public async Task HandleAsync_ShouldEvictSeriesCaches_WhenEdited()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string seriesKey = "edit-series-cache-test";
        await cache.GetOrSetAsync(seriesKey, _ => Task.FromResult("cached-series"), tags: [CacheDescriptors.Series.Tag], token: ct);

        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, name: "Series Eviction Tournament", startDate: season.StartDate, endDate: season.StartDate);

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var seriesAfter = await cache.GetOrSetAsync(seriesKey, _ => Task.FromResult("fresh-series"), token: ct);
        seriesAfter.ShouldBe("fresh-series");
    }

    [Theory(DisplayName = "HandleAsync evicts the champions and bowler titles caches only when name, end date or type changes")]
    [InlineData(true, "fresh-value")]
    [InlineData(false, "cached-value")]
    public async Task HandleAsync_ShouldEvictChampionAndTitleCaches_OnlyWhenChampionDetailsChange(bool rename, string expectedValue)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string championsKey = "edit-tournament-champions-cache-test";
        const string titlesKey = "edit-tournament-titles-cache-test";
        await cache.GetOrSetAsync(championsKey, _ => Task.FromResult("cached-value"), tags: ["neba:tournaments:champions"], token: ct);
        await cache.GetOrSetAsync(titlesKey, _ => Task.FromResult("cached-value"), tags: ["neba:bowlers", "neba:bowlers:any"], token: ct);

        var handler = CreateHandler();
        var command = ValidCommand(
            tournament.Id,
            name: rename ? "Renamed Tournament" : tournament.Name,
            tournamentType: tournament.TournamentType,
            startDate: tournament.StartDate,
            endDate: tournament.EndDate,
            statsEligible: tournament.StatsEligible,
            entryFee: tournament.EntryFee,
            nebaAddedMoney: tournament.NebaAddedMoney);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var champions = await cache.GetOrSetAsync(championsKey, _ => Task.FromResult("fresh-value"), token: ct);
        champions.ShouldBe(expectedValue);
        var titles = await cache.GetOrSetAsync(titlesKey, _ => Task.FromResult("fresh-value"), token: ct);
        titles.ShouldBe(expectedValue);
    }

    [Fact(DisplayName = "HandleAsync invalidates the new season's cache tag when the season changes")]
    public async Task HandleAsync_ShouldInvalidateNewSeasonCacheTag_WhenSeasonChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var originalSeason = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 6, 30), ct);
        var newSeason = await SeedSeasonAsync(new DateOnly(2025, 7, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(originalSeason, ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();

        var newSeasonCacheKey = $"neba:tournaments:{newSeason.Id}:list";
        var newSeasonCacheTag = $"neba:tournaments:{newSeason.Id}";
        await cache.GetOrSetAsync(newSeasonCacheKey, _ => Task.FromResult("cached-list"), tags: [newSeasonCacheTag], token: ct);

        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, startDate: newSeason.StartDate, endDate: newSeason.StartDate);

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var listAfterEdit = await cache.GetOrSetAsync(newSeasonCacheKey, _ => Task.FromResult("fresh-list"), token: ct);
        listAfterEdit.ShouldBe("fresh-list");
    }

    [Fact(DisplayName = "HandleAsync invalidates the season stats cache tag when stats eligibility changes")]
    public async Task HandleAsync_ShouldInvalidateSeasonStatsCacheTag_WhenStatsEligibilityChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var statsCacheKey = $"neba:stats:seasons:{season.Id}:bowlers";

        await cache.GetOrSetAsync(
            statsCacheKey, _ => Task.FromResult("cached-stats"), tags: [$"neba:stats:seasons:{season.Id}"], token: ct);

        var command = ValidCommand(
            tournament.Id,
            startDate: season.StartDate,
            endDate: season.StartDate,
            statsEligible: !tournament.StatsEligible);

        // Act
        await CreateHandler().HandleAsync(command, ct);

        // Assert
        var statsAfterEdit = await cache.GetOrSetAsync(statsCacheKey, _ => Task.FromResult("fresh-stats"), token: ct);
        statsAfterEdit.ShouldBe("fresh-stats");
    }

    [Fact(DisplayName = "HandleAsync keeps the season stats cache when neither eligibility nor season changes")]
    public async Task HandleAsync_ShouldKeepSeasonStatsCache_WhenEligibilityAndSeasonAreUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var statsCacheKey = $"neba:stats:seasons:{season.Id}:bowlers";

        await cache.GetOrSetAsync(
            statsCacheKey, _ => Task.FromResult("cached-stats"), tags: [$"neba:stats:seasons:{season.Id}"], token: ct);

        var command = ValidCommand(
            tournament.Id,
            name: "Renamed Tournament",
            startDate: season.StartDate,
            endDate: season.StartDate,
            statsEligible: tournament.StatsEligible);

        // Act
        await CreateHandler().HandleAsync(command, ct);

        // Assert
        var statsAfterEdit = await cache.GetOrSetAsync(statsCacheKey, _ => Task.FromResult("fresh-stats"), token: ct);
        statsAfterEdit.ShouldBe("cached-stats");
    }

    [Fact(DisplayName = "HandleAsync rejects a logo that is not a pending upload or the current logo")]
    public async Task HandleAsync_ShouldReturnValidationError_WhenLogoWasNeverUploaded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var foreignLogo = StoredFileFactory.Create(container: "documents", path: "bylaws.pdf");
        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, startDate: season.StartDate, endDate: season.StartDate, logo: foreignLogo);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Logo.NotUploaded");
    }

    [Fact(DisplayName = "HandleAsync forbids a logo change when the caller is denied the logo permission")]
    public async Task HandleAsync_ShouldReturnForbidden_WhenLogoChangeDeniedAndLogoChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var previousLogo = StoredFileFactory.Create(container: "tournament-logos", path: "old-logo.png");
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id,
            logo: previousLogo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var newLogo = StoredFileFactory.Create(container: "tournament-logos", path: "new-logo.png");
        await _dbContext.PendingUploads.AddAsync(PendingUploadFactory.Create(container: newLogo.Container, path: newLogo.Path), ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler(permissionDenialReader: DenialReader(denied: true));
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate, logo: newLogo);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Logo.ChangeDenied");
        result.FirstError.Type.ShouldBe(ErrorType.Forbidden);
        var persisted = await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct);
        persisted.Logo.ShouldNotBeNull();
        persisted.Logo.Path.ShouldBe(previousLogo.Path);
    }

    [Fact(DisplayName = "HandleAsync allows other edits when the caller is denied the logo permission and the logo is unchanged")]
    public async Task HandleAsync_ShouldSucceed_WhenLogoChangeDeniedAndLogoUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var logo = StoredFileFactory.Create(container: "tournament-logos", path: "same-logo.png");
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id,
            logo: logo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler(permissionDenialReader: DenialReader(denied: true));
        var command = ValidCommand(
            tournament.Id,
            name: "Renamed Tournament",
            startDate: season.StartDate,
            endDate: season.StartDate,
            logo: StoredFileFactory.Create(container: logo.Container, path: logo.Path));

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync allows no logo before and after when the caller is denied the logo permission")]
    public async Task HandleAsync_ShouldSucceed_WhenLogoChangeDeniedAndBothLogosAreNull()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler(permissionDenialReader: DenialReader(denied: true));
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate, logo: null);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync does not look up the logo denial when the logo is unchanged")]
    public async Task HandleAsync_ShouldNotCheckLogoDenial_WhenLogoUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var lookups = 0;
        var handler = CreateHandler(permissionDenialReader: DenialReader(denied: true, onLookup: () => lookups++));
        var command = ValidCommand(
            tournament.Id,
            startDate: season.StartDate,
            endDate: season.StartDate,
            logo: null);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        lookups.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync enqueues a delete job for the previous logo when the logo is replaced")]
    public async Task HandleAsync_ShouldEnqueueDeleteJob_WhenLogoIsReplaced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var previousLogo = StoredFileFactory.Create(container: "tournament-logos", path: "old-logo.png");
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id,
            logo: previousLogo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var newLogo = StoredFileFactory.Create(container: "tournament-logos", path: "new-logo.png");
        await _dbContext.PendingUploads.AddAsync(PendingUploadFactory.Create(container: newLogo.Container, path: newLogo.Path), ct);
        await _dbContext.SaveChangesAsync(ct);

        DeleteTournamentFilesJob? scheduledJob = null;
        var schedulerMock = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        schedulerMock
            .Setup(s => s.Enqueue(It.IsAny<DeleteTournamentFilesJob>()))
            .Callback<IBackgroundJob>(job => scheduledJob = (DeleteTournamentFilesJob)job)
            .Returns("job-id");

        var handler = CreateHandler(schedulerMock.Object);
        var command = ValidCommand(tournament.Id, startDate: season.StartDate, endDate: season.StartDate, logo: newLogo);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        scheduledJob.ShouldNotBeNull();
        var file = scheduledJob.Files.ShouldHaveSingleItem();
        file.Container.ShouldBe(previousLogo.Container);
        file.Path.ShouldBe(previousLogo.Path);
    }

    [Fact(DisplayName = "HandleAsync does not enqueue a delete job when only the logo metadata differs from the current logo")]
    public async Task HandleAsync_ShouldNotEnqueueDeleteJob_WhenOnlyLogoMetadataDiffers()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var logo = StoredFileFactory.Create(container: "tournament-logos", path: "same-logo.png", contentType: "image/png", sizeInBytes: 2048);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id,
            logo: logo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var schedulerMock = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        var handler = CreateHandler(schedulerMock.Object);
        var command = ValidCommand(
            tournament.Id,
            startDate: season.StartDate,
            endDate: season.StartDate,
            logo: StoredFileFactory.Create(container: logo.Container, path: logo.Path, contentType: "image/jpeg", sizeInBytes: 1));

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var persisted = await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct);
        persisted.Logo.ShouldNotBeNull();
        persisted.Logo.ContentType.ShouldBe("image/png");
        persisted.Logo.SizeInBytes.ShouldBe(2048);
    }

    [Fact(DisplayName = "HandleAsync does not enqueue a delete job when the logo is unchanged")]
    public async Task HandleAsync_ShouldNotEnqueueDeleteJob_WhenLogoIsUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var logo = StoredFileFactory.Create(container: "tournament-logos", path: "same-logo.png");
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            seasonId: season.Id,
            logo: logo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var schedulerMock = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        var handler = CreateHandler(schedulerMock.Object);
        var command = ValidCommand(
            tournament.Id,
            startDate: season.StartDate,
            endDate: season.StartDate,
            logo: StoredFileFactory.Create(container: logo.Container, path: logo.Path, contentType: logo.ContentType, sizeInBytes: logo.SizeInBytes));

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync removes the pending upload record for the logo when command is valid")]
    public async Task HandleAsync_ShouldRemovePendingUpload_ForLogo_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);

        var logo = StoredFileFactory.Create(container: "logo-pending-container", path: "logo-pending.jpg");
        var pendingUpload = PendingUploadFactory.Create(container: logo.Container, path: logo.Path);
        await _dbContext.PendingUploads.AddAsync(pendingUpload, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, startDate: season.StartDate, endDate: season.StartDate, logo: logo);

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var stillPending = await _dbContext.PendingUploads.AsNoTracking()
            .AnyAsync(p => p.Container == logo.Container && p.Path == logo.Path, ct);
        stillPending.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync leaves the oil pattern, reveal time and saved categories alone when the tournament has a pattern")]
    public async Task HandleAsync_ShouldKeepPatternRevealTimeAndCategories_WhenPatternIsSet()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var oilPattern = OilPatternFactory.Create();
        await _dbContext.OilPatterns.AddAsync(oilPattern, ct);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            patternRatioCategory: PatternRatioCategory.Sport,
            patternLengthCategory: PatternLengthCategory.ShortPattern,
            seasonId: season.Id);
        var revealAt = Now.AddDays(-3);
        tournament.SetOilPattern(oilPattern.Id, revealAt);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate, patternLengthCategory: PatternLengthCategory.LongPattern);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await _dbContext.Tournaments.AsNoTracking().Include(t => t.OilPatterns).SingleAsync(t => t.Id == tournament.Id, ct);
        saved.OilPatterns.ShouldHaveSingleItem().OilPatternId.ShouldBe(oilPattern.Id);
        saved.OilPatternRevealDateTime.ShouldBe(revealAt);
        saved.PatternLengthCategory.ShouldBe(PatternLengthCategory.ShortPattern);
        saved.PatternRatioCategory.ShouldBe(PatternRatioCategory.Sport);
    }

    [Fact(DisplayName = "HandleAsync keeps the saved categories when the caller did not edit them, though the pattern is gone")]
    public async Task HandleAsync_ShouldKeepSavedCategories_WhenCallerDidNotEditThem()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate,
            endDate: season.StartDate,
            patternRatioCategory: PatternRatioCategory.Sport,
            patternLengthCategory: PatternLengthCategory.ShortPattern,
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate,
            patternLengthCategory: PatternLengthCategory.LongPattern, keepPatternCategories: true);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct);
        saved.PatternLengthCategory.ShouldBe(PatternLengthCategory.ShortPattern);
        saved.PatternRatioCategory.ShouldBe(PatternRatioCategory.Sport);
    }

    [Fact(DisplayName = "HandleAsync schedules the reveal cache eviction when a hidden pattern's tournament moves season")]
    public async Task HandleAsync_ShouldScheduleEvictionJob_WhenSeasonChangesBeforeReveal()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var originalSeason = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 6, 30), ct);
        var newSeason = await SeedSeasonAsync(new DateOnly(2025, 7, 1), new DateOnly(2025, 12, 31), ct);
        var revealAt = Now.AddDays(3);
        var tournament = TournamentFactory.Create(
            startDate: originalSeason.StartDate, endDate: originalSeason.StartDate, seasonId: originalSeason.Id,
            oilPatternRevealDateTime: revealAt);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        var timeProvider = new FakeTimeProvider(Now);
        var schedulerMock = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        schedulerMock
            .Setup(scheduler => scheduler.Schedule(
                It.Is<EvictOilPatternRevealCacheJob>(job => job.SeasonId == newSeason.Id), revealAt))
            .Returns("job-id");

        var handler = CreateHandler(schedulerMock.Object, timeProvider);
        var command = ValidCommand(
            tournament.Id, startDate: newSeason.StartDate, endDate: newSeason.StartDate);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        schedulerMock.Verify(scheduler => scheduler.Schedule(It.IsAny<EvictOilPatternRevealCacheJob>(), revealAt), Times.Once);
    }

    [Fact(DisplayName = "HandleAsync does not schedule another eviction job when the season is unchanged")]
    public async Task HandleAsync_ShouldNotScheduleEvictionJob_WhenSeasonIsUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate, endDate: season.StartDate, seasonId: season.Id,
            oilPatternRevealDateTime: Now.AddDays(3));
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        var schedulerMock = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        var handler = CreateHandler(schedulerMock.Object, new FakeTimeProvider(Now));
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync does not schedule an eviction job when the tournament has no reveal date")]
    public async Task HandleAsync_ShouldNotScheduleEvictionJob_WhenOilPatternRevealDateTimeIsNull()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var schedulerMock = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        var handler = CreateHandler(schedulerMock.Object);
        var command = ValidCommand(
            tournament.Id, startDate: season.StartDate, endDate: season.StartDate);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync evicts the eligible-bowlers cache tag when the edit moves the tournament to another season")]
    public async Task HandleAsync_ShouldEvictEligibleBowlersTag_WhenSeasonChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var originalSeason = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 6, 30), ct);
        var newSeason = await SeedSeasonAsync(new DateOnly(2025, 7, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(originalSeason, ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string key = "edit-eligible-bowlers-cache-test";
        await cache.GetOrSetAsync(key, _ => Task.FromResult("stale"), tags: [CacheDescriptors.Tournaments.EligibleBowlersTag], token: ct);
        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, startDate: newSeason.StartDate, endDate: newSeason.StartDate);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync(key, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "HandleAsync keeps the eligible-bowlers cache tag when the edit stays in the same season")]
    public async Task HandleAsync_ShouldKeepEligibleBowlersTag_WhenSeasonUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string key = "edit-eligible-bowlers-kept-cache-test";
        await cache.GetOrSetAsync(key, _ => Task.FromResult("stale"), tags: [CacheDescriptors.Tournaments.EligibleBowlersTag], token: ct);
        var handler = CreateHandler();
        var command = ValidCommand(tournament.Id, startDate: season.StartDate, endDate: season.StartDate);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync(key, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("stale");
    }

    [Fact(DisplayName = "HandleAsync clears the sponsor page cache when the command is valid")]
    public async Task HandleAsync_ShouldInvalidateSponsorCacheTag_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string key = "sponsor-page-cache-test";
        await cache.GetOrSetAsync(key, _ => Task.FromResult("stale"), tags: ["neba:sponsorships"], token: ct);

        // Act
        var result = await CreateHandler().HandleAsync(
            ValidCommand(tournament.Id, name: "Renamed Tournament", startDate: season.StartDate, endDate: season.StartDate), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync(key, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "HandleAsync should refuse a team type while the tournament has side prize funds")]
    public async Task HandleAsync_ShouldRefuseTeamType_WhenSidePrizeFundsExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        _dbContext.SidePrizeFunds.Add(SidePrizeFundFactory.Create(tournament.Id));
        await _dbContext.SaveChangesAsync(ct);
        var command = ValidCommand(tournament.Id, startDate: season.StartDate, endDate: season.StartDate) with
        {
            TournamentType = TournamentType.Doubles
        };

        // Act
        var result = await CreateHandler().HandleAsync(command, ct);

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.SinglesOnly);
    }

    [Fact(DisplayName = "HandleAsync should refuse a team type while someone else holds the side prize funds")]
    public async Task HandleAsync_ShouldReturnBusy_WhenSidePrizeFundsAreLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31), ct);
        var tournament = await SeedTournamentAsync(season, ct);
        var command = ValidCommand(tournament.Id, startDate: season.StartDate, endDate: season.StartDate) with
        {
            TournamentType = TournamentType.Doubles
        };

        // Act
        var result = await CreateHandler(locks: Locks(granted: false)).HandleAsync(command, ct);

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.Busy);
    }
}
