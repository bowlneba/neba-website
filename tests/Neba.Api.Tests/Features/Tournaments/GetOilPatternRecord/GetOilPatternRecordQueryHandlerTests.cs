using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetOilPatternRecord;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetOilPatternRecord;

[IntegrationTest]
[Component("Tournaments")]
public sealed class GetOilPatternRecordQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
        => await _dbContext.DisposeAsync();

    private async Task<OilPatternId> SeedPatternAsync()
    {
        var oilPattern = OilPatternFactory.Create(length: 40, leftRatio: 2m, rightRatio: 3m, kegelId: Guid.NewGuid());
        await using var context = fixture.CreateDbContext();
        context.OilPatterns.Add(oilPattern);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return oilPattern.Id;
    }

    private Task<ErrorOr<OilPatternRecordDto>> HandleAsync(OilPatternId id)
        => new GetOilPatternRecordQueryHandler(_dbContext)
            .HandleAsync(new GetOilPatternRecordQuery { OilPatternId = id }, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "The pattern should come with its tournaments and season names, newest first")]
    public async Task HandleAsync_ShouldReturnTournaments_NewestFirst()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedPatternAsync();
        var season = SeasonFactory.Create(description: "2025-2026 Season",
            startDate: new DateOnly(2025, 9, 1), endDate: new DateOnly(2026, 8, 31));
        var older = TournamentFactory.Create(name: "Fall Open", seasonId: season.Id,
            startDate: new DateOnly(2025, 10, 4), endDate: new DateOnly(2025, 10, 5));
        var newer = TournamentFactory.Create(name: "Spring Classic", seasonId: season.Id,
            startDate: new DateOnly(2026, 3, 14), endDate: new DateOnly(2026, 3, 15));
        older.AddOilPattern(id, TournamentRound.Qualifying);
        newer.AddOilPattern(id, TournamentRound.Qualifying);

        await using (var context = fixture.CreateDbContext())
        {
            context.Seasons.Add(season);
            context.Tournaments.AddRange(older, newer);
            await context.SaveChangesAsync(ct);
        }

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.Value.Tournaments.Select(t => t.Name).ShouldBe(["Spring Classic", "Fall Open"]);
        var first = result.Value.Tournaments.First();
        first.Id.ShouldBe(newer.Id);
        first.Season.ShouldBe("2025-2026 Season");
        first.StartDate.ShouldBe(new DateOnly(2026, 3, 14));
        first.EndDate.ShouldBe(new DateOnly(2026, 3, 15));
    }

    [Fact(DisplayName = "An unused pattern should come with no tournaments and its current version")]
    public async Task HandleAsync_ShouldReturnVersion_WhenPatternIsUnused()
    {
        // Arrange
        var id = await SeedPatternAsync();

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.Value.Tournaments.ShouldBeEmpty();
        result.Value.Version.ShouldBeGreaterThan(0u);
        result.Value.LengthCategory.ShouldBe("Medium");
        result.Value.RatioCategory.ShouldBe("Sport");
        result.Value.Id.ShouldBe(id);
        result.Value.Name.ShouldBe(OilPatternFactory.ValidName);
        result.Value.Length.ShouldBe(40);
        result.Value.Volume.ShouldBe(OilPatternFactory.ValidVolume);
        result.Value.LeftRatio.ShouldBe(2m);
        result.Value.RightRatio.ShouldBe(3m);
        result.Value.KegelId.ShouldNotBeNull();
    }

    [Fact(DisplayName = "A missing pattern should return not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenPatternIsMissing()
    {
        // Arrange

        // Act
        var result = await HandleAsync(OilPatternId.New());

        // Assert
        result.FirstError.Code.ShouldBe("OilPattern.NotFound");
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }
}