using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Caching;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.SetScholarships;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.TaxReporting.SetScholarships;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class SetScholarshipsCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly FusionCache _cache = new(new FusionCacheOptions());
    private Season _season = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _season = TaxReportingSeed.WideSeason();
        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(_season);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
    }

    private async Task<(Bowler Bowler, Tournament Tournament)> SeedAsync(DateOnly dateOfBirth)
    {
        var bowler = BowlerFactory.Create(
            dateOfBirth: dateOfBirth,
            address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates));
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2026, 6, 6),
            endDate: new DateOnly(2026, 6, 7),
            seasonId: _season.Id,
            status: TournamentStatus.Completed,
            results: [TournamentResultFactory.Create(bowlerId: bowler.Id, prizeMoney: 2_100m)]);

        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return (bowler, tournament);
    }

    private async Task<ErrorOr.ErrorOr<ErrorOr.Updated>> SetAsync(
        BowlerId bowlerId, TournamentId tournamentId, bool isScholarship, int year = 2026)
    {
        await using var db = fixture.CreateDbContext();
        var handler = new SetScholarshipsCommandHandler(db, _cache, NullLogger<SetScholarshipsCommandHandler>.Instance);

        return await handler.HandleAsync(
            new SetScholarshipsCommand
            {
                Year = year,
                BowlerId = bowlerId,
                Marks = [new ScholarshipMark(tournamentId, isScholarship)]
            },
            TestContext.Current.CancellationToken);
    }

    private async Task<bool> ReadMarkAsync(TournamentId tournamentId)
    {
        await using var db = fixture.CreateDbContext();

        return await db.Tournaments
            .Where(tournament => tournament.Id == tournamentId)
            .SelectMany(tournament => tournament.Results)
            .Select(result => result.IsScholarship)
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "The mark should be saved and cleared for a youth bowler")]
    [InlineData(true, TestDisplayName = "Mark")]
    [InlineData(false, TestDisplayName = "Mark then clear")]
    public async Task HandleAsync_ShouldSaveMark(bool keep)
    {
        // Arrange
        var (bowler, tournament) = await SeedAsync(new DateOnly(2010, 3, 1));

        // Act
        var result = await SetAsync(bowler.Id, tournament.Id, isScholarship: true);
        if (!keep)
        {
            result = await SetAsync(bowler.Id, tournament.Id, isScholarship: false);
        }

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadMarkAsync(tournament.Id)).ShouldBe(keep);
    }

    [Fact(DisplayName = "An adult's prize should be refused and left unmarked")]
    public async Task HandleAsync_ShouldRefuseAdult()
    {
        // Arrange
        var (bowler, tournament) = await SeedAsync(new DateOnly(2000, 5, 1));

        // Act
        var result = await SetAsync(bowler.Id, tournament.Id, isScholarship: true);

        // Assert
        result.FirstError.ShouldBe(TournamentResultErrors.ScholarshipNotAllowed);
        (await ReadMarkAsync(tournament.Id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "A tournament of another year should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenYearDiffers()
    {
        // Arrange
        var (bowler, tournament) = await SeedAsync(new DateOnly(2010, 3, 1));

        // Act
        var result = await SetAsync(bowler.Id, tournament.Id, isScholarship: true, year: 2025);

        // Assert
        result.FirstError.ShouldBe(TournamentResultErrors.NotFound);
    }

    [Fact(DisplayName = "One refused change should leave every prize as it was")]
    public async Task HandleAsync_ShouldSaveNothing_WhenOneMarkFails()
    {
        // Arrange
        var (bowler, tournament) = await SeedAsync(new DateOnly(2010, 3, 1));
        await using var db = fixture.CreateDbContext();
        var handler = new SetScholarshipsCommandHandler(db, _cache, NullLogger<SetScholarshipsCommandHandler>.Instance);

        // Act
        var result = await handler.HandleAsync(
            new SetScholarshipsCommand
            {
                Year = 2026,
                BowlerId = bowler.Id,
                Marks = [new ScholarshipMark(tournament.Id, true), new ScholarshipMark(TournamentId.New(), true)]
            },
            TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(TournamentResultErrors.NotFound);
        (await ReadMarkAsync(tournament.Id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "A save should drop the season's cached stats")]
    public async Task HandleAsync_ShouldEvictSeasonStats()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (bowler, tournament) = await SeedAsync(new DateOnly(2010, 3, 1));
        await _cache.SetAsync("season-stats", 1, tags: [CacheDescriptors.Stats.SeasonTag(_season.Id)], token: ct);

        // Act
        await SetAsync(bowler.Id, tournament.Id, isScholarship: true);

        // Assert
        (await _cache.TryGetAsync<int>("season-stats", token: ct)).HasValue.ShouldBeFalse();
    }
}
