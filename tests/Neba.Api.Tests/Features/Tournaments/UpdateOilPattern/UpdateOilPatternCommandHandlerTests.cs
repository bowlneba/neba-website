using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.UpdateOilPattern;
using Neba.Api.Kegel;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Kegel;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.UpdateOilPattern;

[IntegrationTest]
[Component("Tournaments")]
public sealed class UpdateOilPatternCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private ServiceProvider _serviceProvider = null!;
    private readonly FakeLogger<UpdateOilPatternCommandHandler> _logger = new();

    private void ShouldHaveLogged(string message)
    {
        var record = _logger.Collector.GetSnapshot().Where(r => r.Message.Contains(message, StringComparison.Ordinal)).ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
    }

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

    private IFusionCache Cache => _serviceProvider.GetRequiredService<IFusionCache>();

    // Strict with no setup by default, so a test that must not ask Kegel fails if it does.
    private UpdateOilPatternCommandHandler CreateHandler(IKegelPatternLibrary? kegel = null)
        => new(
            _dbContext,
            kegel ?? new Mock<IKegelPatternLibrary>(MockBehavior.Strict).Object,
            Cache,
            _logger);

    private static IKegelPatternLibrary KegelAnswering(Guid kegelId, string name, KegelCheckResult result)
    {
        var kegel = new Mock<IKegelPatternLibrary>(MockBehavior.Strict);
        kegel.Setup(k => k.CheckAsync(kegelId, name, It.IsAny<CancellationToken>())).ReturnsAsync(result);

        return kegel.Object;
    }

    private async Task<OilPattern> SeedAsync(Guid? kegelId = null)
    {
        var oilPattern = OilPatternFactory.Create(kegelId: kegelId);
        await using var context = fixture.CreateDbContext();
        context.OilPatterns.Add(oilPattern);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return oilPattern;
    }

    private async Task<OilPattern> ReadAsync(OilPatternId id)
    {
        await using var context = fixture.CreateDbContext();
        return await context.OilPatterns.AsNoTracking()
            .SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken);
    }

    private static UpdateOilPatternCommand Command(
        OilPattern pattern, string? name = null, int? length = null, Guid? kegelId = null, uint? version = null)
        => new()
        {
            OilPatternId = pattern.Id,
            Version = version ?? pattern.Version,
            Name = name ?? pattern.Name,
            Length = length ?? pattern.Length,
            Volume = pattern.Volume,
            LeftRatio = pattern.LeftRatio,
            RightRatio = pattern.RightRatio,
            KegelId = kegelId ?? pattern.KegelId
        };

    [Fact(DisplayName = "HandleAsync saves the new details without asking Kegel when the ID and name are unchanged")]
    public async Task HandleAsync_ShouldSaveWithoutKegelCheck_WhenIdAndNameAreUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = await SeedAsync(Guid.NewGuid());

        // Act
        var result = await CreateHandler().HandleAsync(Command(pattern, length: 41), ct);

        // Assert
        result.Value.Warnings.ShouldBeEmpty();
        (await ReadAsync(pattern.Id)).Length.ShouldBe(41);
    }

    [Theory(DisplayName = "HandleAsync asks Kegel when the name or the Kegel ID changes, and passes the warning back")]
    [InlineData(true, TestDisplayName = "name changed")]
    [InlineData(false, TestDisplayName = "Kegel ID changed")]
    public async Task HandleAsync_ShouldCheckKegel_WhenNameOrIdChanges(bool nameChanges)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = await SeedAsync(Guid.NewGuid());
        var name = nameChanges ? "Viper" : pattern.Name;
        var kegelId = nameChanges ? pattern.KegelId!.Value : Guid.NewGuid();
        var kegel = KegelAnswering(kegelId, name, KegelCheckResultFactory.Create(KegelCheckOutcome.NameMismatch, "Cobra"));

        // Act
        var result = await CreateHandler(kegel).HandleAsync(Command(pattern, name: name, kegelId: kegelId), ct);

        // Assert
        result.Value.Warnings.ShouldHaveSingleItem()
            .ShouldBe(new KegelWarning(OilPatternKegelWarningCodes.NameMismatch, "Cobra"));
        var saved = await ReadAsync(pattern.Id);
        saved.Name.ShouldBe(name);
        saved.KegelId.ShouldBe(kegelId);
    }

    [Fact(DisplayName = "HandleAsync saves nothing when Kegel does not have the pattern")]
    public async Task HandleAsync_ShouldSaveNothing_WhenKegelRefusesTheId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = await SeedAsync();
        var kegelId = Guid.NewGuid();
        var kegel = KegelAnswering(kegelId, pattern.Name, KegelCheckResultFactory.Create(KegelCheckOutcome.NotFound));

        // Act
        var result = await CreateHandler(kegel).HandleAsync(Command(pattern, kegelId: kegelId), ct);

        // Assert
        result.FirstError.Code.ShouldBe("OilPattern.KegelId.NotFound");
        (await ReadAsync(pattern.Id)).KegelId.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync refuses a stale version")]
    public async Task HandleAsync_ShouldReturnConflict_WhenVersionIsStale()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = await SeedAsync();

        // Act
        var result = await CreateHandler().HandleAsync(Command(pattern, length: 41, version: pattern.Version + 1), ct);

        // Assert
        result.FirstError.Code.ShouldBe("OilPattern.ConcurrentChange");
        (await ReadAsync(pattern.Id)).Length.ShouldBe(pattern.Length);
    }

    [Fact(DisplayName = "HandleAsync refuses when the pattern changes while it is being saved")]
    public async Task HandleAsync_ShouldReturnConflict_WhenPatternChangesMidSave()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = await SeedAsync();
        _dbContext.SavingChanges += (_, _) =>
        {
            using var other = fixture.CreateDbContext();
            other.OilPatterns.Where(p => p.Id == pattern.Id)
                .ExecuteUpdate(setters => setters.SetProperty(p => p.Length, 45));
        };

        // Act
        var result = await CreateHandler().HandleAsync(Command(pattern, length: 41), ct);

        // Assert
        result.FirstError.Code.ShouldBe("OilPattern.ConcurrentChange");
        (await ReadAsync(pattern.Id)).Length.ShouldBe(45);
        ShouldHaveLogged("changed while it was being saved");
    }

    [Fact(DisplayName = "HandleAsync refuses another pattern's Kegel ID")]
    public async Task HandleAsync_ShouldReturnConflict_WhenKegelIdIsTaken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var kegelId = Guid.NewGuid();
        await SeedAsync(kegelId);
        var pattern = await SeedAsync();
        var kegel = KegelAnswering(kegelId, pattern.Name, KegelCheckResultFactory.Create());

        // Act
        var result = await CreateHandler(kegel).HandleAsync(Command(pattern, kegelId: kegelId), ct);

        // Assert
        result.FirstError.Code.ShouldBe("OilPattern.KegelId.AlreadyExists");
        ShouldHaveLogged("already exists");
    }

    [Fact(DisplayName = "HandleAsync returns not found for a missing pattern")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenPatternIsMissing()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await CreateHandler().HandleAsync(Command(OilPatternFactory.Create()), ct);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync evicts the pattern list and the tournaments using the pattern")]
    public async Task HandleAsync_ShouldEvictCacheTags_WhenPatternIsSaved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = await SeedAsync();
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        tournament.AddOilPattern(pattern.Id, TournamentRound.Qualifying);

        await using (var context = fixture.CreateDbContext())
        {
            context.Seasons.Add(season);
            context.Tournaments.Add(tournament);
            await context.SaveChangesAsync(ct);
        }

        string[] tags = ["neba:oil-patterns", $"neba:tournaments:{tournament.Id}", $"neba:tournaments:{season.Id}"];

        foreach (var tag in tags)
        {
            await Cache.GetOrSetAsync(tag + ":key", _ => Task.FromResult("stale"), tags: [tag], token: ct);
        }

        // Act
        await CreateHandler().HandleAsync(Command(pattern, length: 41), ct);

        // Assert
        foreach (var tag in tags)
        {
            (await Cache.GetOrSetAsync(tag + ":key", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh", tag);
        }
    }

    [Fact(DisplayName = "HandleAsync saves with no warning when Kegel matches the pattern")]
    public async Task HandleAsync_ShouldSaveWithoutWarnings_WhenKegelMatches()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = await SeedAsync();
        var kegelId = Guid.NewGuid();
        var kegel = KegelAnswering(kegelId, pattern.Name, KegelCheckResultFactory.Create(KegelCheckOutcome.Matched));

        // Act
        var result = await CreateHandler(kegel).HandleAsync(Command(pattern, kegelId: kegelId), ct);

        // Assert
        result.Value.Warnings.ShouldBeEmpty();
        (await ReadAsync(pattern.Id)).KegelId.ShouldBe(kegelId);
    }

    [Fact(DisplayName = "HandleAsync saves nothing when a value breaks a domain rule")]
    public async Task HandleAsync_ShouldSaveNothing_WhenADomainRuleIsBroken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = await SeedAsync();

        // Act
        var result = await CreateHandler().HandleAsync(Command(pattern, length: 61), ct);

        // Assert
        result.FirstError.Code.ShouldBe("OilPattern.Length.TooLong");
        (await ReadAsync(pattern.Id)).Length.ShouldBe(pattern.Length);
    }

    [Fact(DisplayName = "HandleAsync clears the Kegel ID without asking Kegel")]
    public async Task HandleAsync_ShouldClearKegelId_WithoutKegelCheck()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = await SeedAsync(Guid.NewGuid());
        var command = Command(pattern) with { KegelId = null };

        // Act
        var result = await CreateHandler().HandleAsync(command, ct);

        // Assert
        result.Value.Warnings.ShouldBeEmpty();
        (await ReadAsync(pattern.Id)).KegelId.ShouldBeNull();
    }
}