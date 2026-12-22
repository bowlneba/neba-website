using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Database;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.CreateTournament;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetTournament;
using Neba.Api.Storage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Storage;
using Neba.TestFactory.Tournaments;
using Neba.TestFactory.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.CreateTournament;

[IntegrationTest]
[Component("Tournaments")]
public sealed class CreateTournamentCommandHandlerTests(AppDbContextFixture fixture)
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

    private CreateTournamentCommandHandler CreateHandler(
        AppDbContext? dbContext = null)
    {
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        return new CreateTournamentCommandHandler(dbContext ?? _dbContext, cache, NullLogger<CreateTournamentCommandHandler>.Instance);
    }

    private async Task<Season> SeedSeasonAsync(CancellationToken ct)
    {
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.SaveChangesAsync(ct);
        return season;
    }

    private static CreateTournamentCommand ValidCommand(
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
        TournamentId? previousTournamentId = null)
        => new()
        {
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
            PatternLengthCategory = patternLengthCategory,
            PatternRatioCategory = patternRatioCategory,
            PreviousTournamentId = previousTournamentId
        };

    [Fact(DisplayName = "HandleAsync returns validation error when no season contains the tournament dates")]
    public async Task HandleAsync_ShouldReturnValidationError_WhenNoSeasonForDates()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = CreateHandler();
        var command = ValidCommand(startDate: new DateOnly(2099, 1, 1), endDate: new DateOnly(2099, 1, 2));

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.NoSeasonForDates");
    }

    [Fact(DisplayName = "HandleAsync does not persist a tournament when no season contains the tournament dates")]
    public async Task HandleAsync_ShouldNotPersistTournament_WhenNoSeasonForDates()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = CreateHandler();
        var command = ValidCommand(startDate: new DateOnly(2099, 1, 1), endDate: new DateOnly(2099, 1, 2));

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var count = await _dbContext.Tournaments.CountAsync(ct);
        count.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when the bowling center is not found")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenBowlingCenterNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var handler = CreateHandler();
        var missingCertificationNumber = CertificationNumberFactory.Create("99999");
        var command = ValidCommand(bowlingCenterId: missingCertificationNumber);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        result.FirstError.Code.ShouldBe("Tournament.BowlingCenterNotFound");
    }

    [Fact(DisplayName = "HandleAsync succeeds when the bowling center exists")]
    public async Task HandleAsync_ShouldSucceed_WhenBowlingCenterExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var bowlingCenter = BowlingCenterFactory.Create();
        await _dbContext.BowlingCenters.AddAsync(bowlingCenter, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = ValidCommand(bowlingCenterId: bowlingCenter.CertificationNumber);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when the previous tournament is not found")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenPreviousTournamentNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(previousTournamentId: TournamentId.New());

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        result.FirstError.Code.ShouldBe("Tournament.PreviousTournament.NotFound");
        (await _dbContext.Tournaments.CountAsync(ct)).ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync stores the previous tournament when it exists, has the same type and ended earlier")]
    public async Task HandleAsync_ShouldStorePreviousTournament_WhenValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(ct);
        var previous = TournamentFactory.Create(
            tournamentType: TournamentType.Doubles,
            startDate: TournamentFactory.ValidStartDate.AddYears(-1),
            endDate: TournamentFactory.ValidEndDate.AddYears(-1),
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(previous, ct);
        await _dbContext.SaveChangesAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(tournamentType: TournamentType.Doubles, previousTournamentId: previous.Id);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var created = await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == result.Value, ct);
        created.PreviousTournamentId.ShouldBe(previous.Id);
    }

    [Fact(DisplayName = "HandleAsync evicts the cached season list of the previous tournament's season, which shows its next tournament")]
    public async Task HandleAsync_ShouldEvictPreviousTournamentSeasonList_WhenCreatedWithPreviousTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var earlierSeason = SeasonFactory.Create(startDate: new DateOnly(2024, 1, 1), endDate: new DateOnly(2024, 12, 31));
        await _dbContext.Seasons.AddAsync(earlierSeason, ct);
        var previous = TournamentFactory.Create(
            tournamentType: TournamentType.Doubles,
            startDate: TournamentFactory.ValidStartDate.AddYears(-1),
            endDate: TournamentFactory.ValidEndDate.AddYears(-1),
            seasonId: earlierSeason.Id);
        await _dbContext.Tournaments.AddAsync(previous, ct);
        await _dbContext.SaveChangesAsync(ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("previous-season-list", _ => Task.FromResult("stale"), tags: [$"neba:tournaments:{earlierSeason.Id}"], token: ct);
        var command = ValidCommand(tournamentType: TournamentType.Doubles, previousTournamentId: previous.Id);

        // Act
        var result = await CreateHandler().HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync("previous-season-list", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when another tournament already follows the previous tournament")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenPreviousTournamentAlreadyUsed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(ct);
        var previous = TournamentFactory.Create(
            tournamentType: TournamentType.Doubles,
            startDate: TournamentFactory.ValidStartDate.AddYears(-2),
            endDate: TournamentFactory.ValidEndDate.AddYears(-2),
            seasonId: season.Id);
        var follower = TournamentFactory.Create(
            tournamentType: TournamentType.Doubles,
            startDate: TournamentFactory.ValidStartDate.AddYears(-1),
            endDate: TournamentFactory.ValidEndDate.AddYears(-1),
            seasonId: season.Id,
            previousTournament: PreviousTournamentFactsFactory.Create(previous.Id, TournamentType.Doubles, previous.EndDate));
        await _dbContext.Tournaments.AddRangeAsync([previous, follower], ct);
        await _dbContext.SaveChangesAsync(ct);
        var command = ValidCommand(tournamentType: TournamentType.Doubles, previousTournamentId: previous.Id);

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
        var season = await SeedSeasonAsync(ct);
        var previous = TournamentFactory.Create(
            tournamentType: TournamentType.Doubles,
            startDate: TournamentFactory.ValidStartDate.AddYears(-2),
            endDate: TournamentFactory.ValidEndDate.AddYears(-2),
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(previous, ct);
        await _dbContext.SaveChangesAsync(ct);

        // The competing request lands after the handler's check passes and before its save.
        var competing = new BeforeSaveInterceptor(async () =>
        {
            await using var other = fixture.CreateDbContext();
            await other.Tournaments.AddAsync(
                TournamentFactory.Create(
                    tournamentType: TournamentType.Doubles,
                    startDate: TournamentFactory.ValidStartDate.AddYears(-1),
                    endDate: TournamentFactory.ValidEndDate.AddYears(-1),
                    seasonId: season.Id,
                    previousTournament: PreviousTournamentFactsFactory.Create(previous.Id, TournamentType.Doubles, previous.EndDate)),
                ct);
            await other.SaveChangesAsync(ct);
        });
        await using var racingContext = fixture.CreateDbContext(competing);
        var command = ValidCommand(tournamentType: TournamentType.Doubles, previousTournamentId: previous.Id);

        // Act
        var result = await CreateHandler(dbContext: racingContext).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        result.FirstError.Code.ShouldBe("Tournament.PreviousTournament.AlreadyUsed");
    }

    [Fact(DisplayName = "HandleAsync returns a type mismatch error when the previous tournament is a different type")]
    public async Task HandleAsync_ShouldReturnTypeMismatch_WhenPreviousIsDifferentType()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(ct);
        var previous = TournamentFactory.Create(
            tournamentType: TournamentType.Trios,
            startDate: TournamentFactory.ValidStartDate.AddYears(-1),
            endDate: TournamentFactory.ValidEndDate.AddYears(-1),
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(previous, ct);
        await _dbContext.SaveChangesAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(tournamentType: TournamentType.Doubles, previousTournamentId: previous.Id);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.PreviousTournament.TypeMismatch");
    }

    [Fact(DisplayName = "HandleAsync stores the provided pattern categories")]
    public async Task HandleAsync_ShouldStorePatternCategories_WhenProvided()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(
            name: "Tournament Without Oil Pattern",
            patternLengthCategory: PatternLengthCategory.LongPattern,
            patternRatioCategory: PatternRatioCategory.Sport);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var persisted = await _dbContext.Tournaments.AsNoTracking()
            .SingleAsync(t => t.Name == "Tournament Without Oil Pattern", ct);
        persisted.PatternLengthCategory.ShouldBe(PatternLengthCategory.LongPattern);
        persisted.PatternRatioCategory.ShouldBe(PatternRatioCategory.Sport);
    }

    [Fact(DisplayName = "HandleAsync returns a validation error when tournament creation fails")]
    public async Task HandleAsync_ShouldReturnValidationError_WhenTournamentCreationFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(name: string.Empty);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Name.Required");
    }

    [Fact(DisplayName = "HandleAsync does not persist a tournament when tournament creation fails")]
    public async Task HandleAsync_ShouldNotPersistTournament_WhenTournamentCreationFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(name: string.Empty);

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var count = await _dbContext.Tournaments.CountAsync(ct);
        count.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync persists the tournament when command is valid")]
    public async Task HandleAsync_ShouldPersistTournament_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(name: "My New Tournament", statsEligible: false, entryFee: 50m);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var persisted = await _dbContext.Tournaments.AsNoTracking()
            .SingleAsync(t => t.Name == "My New Tournament", ct);
        persisted.EntryFee.ShouldBe(50m);
        persisted.StatsEligible.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync persists the NEBA added money when command is valid")]
    public async Task HandleAsync_ShouldPersistNebaAddedMoney_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(name: "Tournament With NEBA Added Money", nebaAddedMoney: 750m);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var persisted = await _dbContext.Tournaments.AsNoTracking()
            .SingleAsync(t => t.Name == "Tournament With NEBA Added Money", ct);
        persisted.NebaAddedMoney.ShouldBe(750m);
    }

    [Fact(DisplayName = "HandleAsync returns the created tournament's id when command is valid")]
    public async Task HandleAsync_ShouldReturnCreatedTournamentId_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(name: "Tournament With Returned Id");

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var persisted = await _dbContext.Tournaments.AsNoTracking()
            .SingleAsync(t => t.Name == "Tournament With Returned Id", ct);
        result.Value.ShouldBe(persisted.Id);
    }

    [Fact(DisplayName = "HandleAsync assigns the tournament to the matched season")]
    public async Task HandleAsync_ShouldAssignTournamentToMatchedSeason_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(ct);
        var handler = CreateHandler();
        var command = ValidCommand(name: "Tournament With Season");

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var persisted = await _dbContext.Tournaments.AsNoTracking()
            .SingleAsync(t => t.Name == "Tournament With Season", ct);
        persisted.SeasonId.ShouldBe(season.Id);
    }

    [Fact(DisplayName = "HandleAsync invalidates the season's tournaments cache tag when command is valid")]
    public async Task HandleAsync_ShouldInvalidateTournamentsCacheTag_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var listCacheKey = $"neba:tournaments:{season.Id}:list";
        var cacheTag = $"neba:tournaments:{season.Id}";

        await cache.GetOrSetAsync(
            listCacheKey,
            _ => Task.FromResult("cached-list"),
            tags: [cacheTag],
            token: ct);

        var handler = CreateHandler();
        var command = ValidCommand(name: "Cache Invalidation Tournament");

        // Act
        await handler.HandleAsync(command, ct);

        // Assert — a stale cached value would be returned by GetOrSetAsync instead of invoking the factory
        var listAfterCreate = await cache.GetOrSetAsync(
            listCacheKey,
            _ => Task.FromResult("fresh-list"),
            token: ct);
        listAfterCreate.ShouldBe("fresh-list");
    }

    [Fact(DisplayName = "HandleAsync does not invalidate the cache tag when tournament creation fails")]
    public async Task HandleAsync_ShouldNotInvalidateCache_WhenTournamentCreationFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonAsync(ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var listCacheKey = $"neba:tournaments:{season.Id}:list";
        var cacheTag = $"neba:tournaments:{season.Id}";

        await cache.GetOrSetAsync(
            listCacheKey,
            _ => Task.FromResult("cached-list"),
            tags: [cacheTag],
            token: ct);

        var handler = CreateHandler();
        var command = ValidCommand(name: string.Empty);

        // Act
        await handler.HandleAsync(command, ct);

        // Assert — the cached value survives since nothing was created
        var listAfterCreate = await cache.GetOrSetAsync(
            listCacheKey,
            _ => Task.FromResult("fresh-list"),
            token: ct);
        listAfterCreate.ShouldBe("cached-list");
    }

    [Fact(DisplayName = "HandleAsync rejects a logo that is not a pending upload")]
    public async Task HandleAsync_ShouldReturnValidationError_WhenLogoWasNeverUploaded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var foreignLogo = StoredFileFactory.Create(container: "documents", path: "bylaws.pdf");
        var handler = CreateHandler();
        var command = ValidCommand(name: "Tournament With Foreign Logo", logo: foreignLogo);

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Logo.NotUploaded");
    }

    [Fact(DisplayName = "HandleAsync removes the pending upload record for the logo when command is valid")]
    public async Task HandleAsync_ShouldRemovePendingUpload_ForLogo_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var logo = StoredFileFactory.Create(container: "logo-pending-container", path: "logo-pending.jpg");
        var pendingUpload = PendingUploadFactory.Create(container: logo.Container, path: logo.Path);
        await _dbContext.PendingUploads.AddAsync(pendingUpload, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = ValidCommand(name: "Tournament With Logo Pending Upload", logo: logo);

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var stillPending = await _dbContext.PendingUploads.AsNoTracking()
            .AnyAsync(p => p.Container == logo.Container && p.Path == logo.Path, ct);
        stillPending.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync does not remove unrelated pending upload records")]
    public async Task HandleAsync_ShouldNotRemoveUnrelatedPendingUploads()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSeasonAsync(ct);
        var unrelatedPendingUpload = PendingUploadFactory.Create(container: "unrelated-container", path: "unrelated-file.jpg");
        await _dbContext.PendingUploads.AddAsync(unrelatedPendingUpload, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = ValidCommand(name: "Tournament Without Matching Pending Upload");

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var stillPending = await _dbContext.PendingUploads.AsNoTracking()
            .AnyAsync(p => p.Container == "unrelated-container" && p.Path == "unrelated-file.jpg", ct);
        stillPending.ShouldBeTrue();
    }
}