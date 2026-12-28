using Azure;

using ErrorOr;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrintSquadScores;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Storage;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.PrintSquadScores;

[IntegrationTest]
[Component("Tournaments")]
public sealed class PrintSquadScoresQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Morning = new(2025, 10, 4, 13, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private Season _season = null!;
    private readonly Mock<IFileStorageService> _storage = new(MockBehavior.Strict);
    private readonly Mock<IImageResizer> _resizer = new(MockBehavior.Strict);
    private readonly FakeLogger<PrintSquadScoresQueryHandler> _logger = new();
    private readonly FusionCache _cache = new(new FusionCacheOptions());

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _season = SeasonFactory.Create(startDate: new DateOnly(2025, 1, 1), endDate: new DateOnly(2025, 12, 31));
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
        _cache.Dispose();
    }

    [Fact(DisplayName = "A squad of another tournament should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenSquadIsNotInTournament()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var squadId = SquadId.New();

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.FirstError.Code.ShouldBe(TournamentErrors.SquadNotFound(squadId).Code);
    }

    [Fact(DisplayName = "A squad with nobody listed should have nothing to print")]
    public async Task HandleAsync_ShouldReturnNothingToPrint_WhenSquadIsEmpty()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var squadId = tournament.Squads.Single().Id;

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.FirstError.Code.ShouldBe(TournamentErrors.NoSquadScoresToPrint(squadId).Code);
    }

    [Fact(DisplayName = "A squad with scores should print as a PDF named for its start on the center's clock")]
    public async Task HandleAsync_ShouldMakeThePdf_WhenSquadHasScores()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var squadId = tournament.Squads.Single().Id;
        await SeedScoreAsync(squadId);

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.FileName.ShouldBe("squad-scores-2025-10-04-0900.pdf");
        result.Value.Content.ShouldNotBeEmpty();
    }

    [Theory(DisplayName = "A logo that cannot be loaded should not stop the sheet")]
    [InlineData(false, TestDisplayName = "Missing")]
    [InlineData(true, TestDisplayName = "Storage failure")]
    public async Task HandleAsync_ShouldStillPrint_WhenLogoCannotBeLoaded(bool storageFails)
    {
        // Arrange
        var logo = StoredFileFactory.Create();
        var tournament = await SeedTournamentAsync(logo: logo);
        var squadId = tournament.Squads.Single().Id;
        await SeedScoreAsync(squadId);
        var setup = _storage.Setup(s => s.GetBytesAsync(logo.Container, logo.Path, TestContext.Current.CancellationToken));
        if (storageFails)
        {
            setup.ThrowsAsync(new RequestFailedException("Storage is down."));
        }
        else
        {
            setup.ReturnsAsync((byte[]?)null);
        }

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.IsError.ShouldBeFalse();
        _storage.VerifyAll();
        var warnings = _logger.Collector.GetSnapshot().Where(log => log.Level == LogLevel.Warning).ToList();
        warnings.Count.ShouldBe(storageFails ? 1 : 0);
        warnings.ShouldAllBe(log => log.Message.Contains(logo.Path));
    }

    [Fact(DisplayName = "The tournament's logo should be turned into PNG for the sheet")]
    public async Task HandleAsync_ShouldConvertTheLogo_WhenTournamentHasOne()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var logo = StoredFileFactory.Create();
        var tournament = await SeedTournamentAsync(logo: logo);
        var squadId = tournament.Squads.Single().Id;
        await SeedScoreAsync(squadId);
        _storage.Setup(s => s.GetBytesAsync(logo.Container, logo.Path, ct)).ReturnsAsync([1, 2, 3]);
        _resizer.Setup(r => r.ToPngAsync(It.IsAny<byte[]>(), ct)).ReturnsAsync(ImageErrors.Unreadable);

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.IsError.ShouldBeFalse();
        _resizer.Verify(r => r.ToPngAsync(It.IsAny<byte[]>(), ct), Times.Once);
    }

    [Fact(DisplayName = "A logo that converts should go on the sheet as PNG")]
    public async Task BuildSheetAsync_ShouldCarryThePng_WhenLogoConverts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var logo = StoredFileFactory.Create();
        var tournament = await SeedTournamentAsync(logo: logo);
        var squadId = tournament.Squads.Single().Id;
        await SeedScoreAsync(squadId);
        byte[] stored = [1, 2, 3];
        byte[] png = [4, 5, 6];
        _storage.Setup(s => s.GetBytesAsync(logo.Container, logo.Path, ct)).ReturnsAsync(stored);
        _resizer.Setup(r => r.ToPngAsync(stored, ct)).ReturnsAsync(png);

        // Act
        var result = await Handler().BuildSheetAsync(Query(tournament.Id, squadId), ct);

        // Assert
        result.Value.Logo.ShouldBe(png);
        result.Value.TournamentName.ShouldBe(tournament.Name);
    }

    [Fact(DisplayName = "A second print should reuse the converted logo")]
    public async Task BuildSheetAsync_ShouldReuseThePng_WhenPrintedAgain()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var logo = StoredFileFactory.Create();
        var tournament = await SeedTournamentAsync(logo: logo);
        var squadId = tournament.Squads.Single().Id;
        await SeedScoreAsync(squadId);
        byte[] stored = [1, 2, 3];
        byte[] png = [4, 5, 6];
        _storage.Setup(s => s.GetBytesAsync(logo.Container, logo.Path, ct)).ReturnsAsync(stored);
        _resizer.Setup(r => r.ToPngAsync(stored, ct)).ReturnsAsync(png);
        await Handler().BuildSheetAsync(Query(tournament.Id, squadId), ct);

        // Act
        var result = await Handler().BuildSheetAsync(Query(tournament.Id, squadId), ct);

        // Assert
        result.Value.Logo.ShouldBe(png);
        _storage.Verify(s => s.GetBytesAsync(logo.Container, logo.Path, ct), Times.Once);
        _resizer.Verify(r => r.ToPngAsync(stored, ct), Times.Once);
    }

    [Fact(DisplayName = "A logo that did not convert should be tried again at the next print")]
    public async Task BuildSheetAsync_ShouldTryTheLogoAgain_WhenItDidNotConvert()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var logo = StoredFileFactory.Create();
        var tournament = await SeedTournamentAsync(logo: logo);
        var squadId = tournament.Squads.Single().Id;
        await SeedScoreAsync(squadId);
        _storage.Setup(s => s.GetBytesAsync(logo.Container, logo.Path, ct)).ReturnsAsync([1, 2, 3]);
        _resizer.Setup(r => r.ToPngAsync(It.IsAny<byte[]>(), ct)).ReturnsAsync(ImageErrors.Unreadable);
        await Handler().BuildSheetAsync(Query(tournament.Id, squadId), ct);

        // Act
        await Handler().BuildSheetAsync(Query(tournament.Id, squadId), ct);

        // Assert
        _resizer.Verify(r => r.ToPngAsync(It.IsAny<byte[]>(), ct), Times.Exactly(2));
    }

    [Fact(DisplayName = "A center that has since closed should still be named")]
    public async Task BuildSheetAsync_ShouldNameTheCenter_WhenItHasClosed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var center = BowlingCenterFactory.Create(name: "Closed Lanes", status: BowlingCenterStatus.Closed);
        _dbContext.Add(center);
        var tournament = await SeedTournamentAsync(bowlingCenterId: center.CertificationNumber);
        var squadId = tournament.Squads.Single().Id;
        await SeedScoreAsync(squadId);

        // Act
        var result = await Handler().BuildSheetAsync(Query(tournament.Id, squadId), ct);

        // Assert
        result.Value.BowlingCenterName.ShouldBe("Closed Lanes");
    }

    private Task<ErrorOr<SquadScoreSheetFileDto>> HandleAsync(TournamentId id, SquadId squadId)
        => Handler().HandleAsync(Query(id, squadId), TestContext.Current.CancellationToken);

    private static PrintSquadScoresQuery Query(TournamentId id, SquadId squadId)
        => new() { TournamentId = id, SquadId = squadId };

    private PrintSquadScoresQueryHandler Handler()
        => new(
            new SquadStandingsReader(_dbContext),
            _dbContext,
            _storage.Object,
            _resizer.Object,
            _cache,
            new FakeTimeProvider(Morning),
            _logger);

    private async Task<Tournament> SeedTournamentAsync(
        StoredFile? logo = null, CertificationNumber? bowlingCenterId = null)
    {
        var tournament = TournamentFactory.Create(
            startDate: DateOnly.FromDateTime(Morning.Date),
            endDate: DateOnly.FromDateTime(Morning.Date),
            bowlingCenterId: bowlingCenterId,
            seasonId: _season.Id,
            logo: logo,
            squads: [SquadFactory.Create(bowlingDateTime: Morning)]);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task SeedScoreAsync(SquadId squadId)
    {
        var bowler = BowlerFactory.Create();
        _dbContext.Add(bowler);
        _dbContext.Add(SquadScoreFactory.Create(squadId, bowler.Id, 1, 200));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}