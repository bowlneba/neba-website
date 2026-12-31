using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Database.Entities;
using Neba.Api.Features.News.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetTournament;
using Neba.Api.Storage;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.News;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Sponsors;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetTournament;

[IntegrationTest]
[Component("Tournaments")]
public sealed class GetTournamentQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    [Fact(DisplayName = "HandleAsync returns TournamentNotFound when tournament does not exist")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentDoesNotExist()
    {
        // Arrange
        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = TournamentId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true },
            TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.NotFound");
    }

    [Fact(DisplayName = "HandleAsync returns tournament detail with correct fields when tournament exists")]
    public async Task HandleAsync_ShouldReturnTournamentDetail_WithCorrectFields_WhenTournamentExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create(description: "2025 Season");
        await _dbContext.Seasons.AddAsync(season, ct);

        var tournament = TournamentFactory.Create(
            name: "NEBA Singles 2025",
            tournamentType: TournamentType.Singles,
            startDate: new DateOnly(2025, 10, 4),
            endDate: new DateOnly(2025, 10, 5),
            statsEligible: true,
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Id.ShouldBe(tournament.Id);
        result.Value.Name.ShouldBe("NEBA Singles 2025");
        result.Value.Season.ShouldBe("2025 Season");
        result.Value.StatsEligible.ShouldBeTrue();
        result.Value.Winners.ShouldBeEmpty();
        result.Value.Results.ShouldBeEmpty();
        result.Value.EntryCount.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync returns the defending teams and team size of the tournament")]
    public async Task HandleAsync_ShouldReturnDefendingChampionsAndTeamSize()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create(startDate: new DateOnly(2020, 1, 1), endDate: new DateOnly(2030, 12, 31));
        await _dbContext.Seasons.AddAsync(season, ct);
        var olderWinners = new[] { BowlerFactory.Create(), BowlerFactory.Create() };
        var truncatedWinners = new[] { BowlerFactory.Create(), BowlerFactory.Create() };
        await _dbContext.Bowlers.AddRangeAsync([.. olderWinners, .. truncatedWinners], ct);

        var older = TournamentFactory.Create(
            name: "Doubles 2025", tournamentType: TournamentType.Doubles,
            startDate: new DateOnly(2025, 3, 7), endDate: new DateOnly(2025, 3, 8), seasonId: season.Id, status: TournamentStatus.Completed);
        foreach (var winner in olderWinners) { older.AddResult(winner.Id, 1, 100m, 10); }
        var truncated = TournamentFactory.Create(
            name: "Doubles 2026", tournamentType: TournamentType.Doubles,
            startDate: new DateOnly(2026, 3, 7), endDate: new DateOnly(2026, 3, 8), seasonId: season.Id, status: TournamentStatus.Truncated,
            previousTournament: PreviousTournamentFactsFactory.Create(older.Id, TournamentType.Doubles, older.EndDate));
        foreach (var winner in truncatedWinners) { truncated.AddResult(winner.Id, 1, 100m, 10); }
        var current = TournamentFactory.Create(
            name: "Doubles 2027", tournamentType: TournamentType.Doubles,
            startDate: new DateOnly(2027, 3, 7), endDate: new DateOnly(2027, 3, 8), seasonId: season.Id,
            previousTournament: PreviousTournamentFactsFactory.Create(truncated.Id, TournamentType.Doubles, truncated.EndDate));
        var alone = TournamentFactory.Create(
            name: "Singles 2027", tournamentType: TournamentType.Singles,
            startDate: new DateOnly(2027, 5, 1), endDate: new DateOnly(2027, 5, 2), seasonId: season.Id);
        await _dbContext.Tournaments.AddRangeAsync([older, truncated, current, alone], ct);
        await _dbContext.SaveChangesAsync(ct);
        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = current.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);
        var singlesResult = await handler.HandleAsync(
            new GetTournamentQuery { Id = alone.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.TeamSize.ShouldBe(2);
        result.Value.DefendingChampions.Select(team => team.TournamentName).ShouldBe(["Doubles 2026", "Doubles 2025"]);
        result.Value.DefendingChampions.First().SourceTruncated.ShouldBeTrue();
        result.Value.DefendingChampions.Last().Undefended.ShouldBeTrue();
        result.Value.DefendingChampions.First().Champions.Count.ShouldBe(2);
        singlesResult.Value.TeamSize.ShouldBe(1);
        singlesResult.Value.DefendingChampions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync returns the previous tournament's ID when the tournament has one")]
    public async Task HandleAsync_ShouldReturnPreviousTournamentId_WhenTournamentHasOne()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);
        var previous = TournamentFactory.Create(
            tournamentType: TournamentType.Doubles,
            startDate: new DateOnly(2024, 10, 4),
            endDate: new DateOnly(2024, 10, 5),
            seasonId: season.Id);
        var tournament = TournamentFactory.Create(
            tournamentType: TournamentType.Doubles,
            seasonId: season.Id,
            previousTournament: PreviousTournamentFactsFactory.Create(
                id: previous.Id, tournamentType: TournamentType.Doubles, endDate: previous.EndDate));
        await _dbContext.Tournaments.AddRangeAsync([previous, tournament], ct);
        await _dbContext.SaveChangesAsync(ct);
        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.PreviousTournamentId.ShouldBe(previous.Id);
    }

    [Theory(DisplayName = "HandleAsync says the finals ratio is missing only where there would be an at-large cut")]
    [InlineData("Singles", "Scheduled", null, true, TestDisplayName = "no ratio")]
    [InlineData("Singles", "Scheduled", 5.0, false, TestDisplayName = "has a ratio")]
    [InlineData("Singles", "Cancelled", null, false, TestDisplayName = "cancelled")]
    [InlineData("Doubles", "Scheduled", null, false, TestDisplayName = "no cut rule")]
    public async Task HandleAsync_ShouldFlagMissingFinalsRatio(string type, string status, double? ratio, bool expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);
        var tournament = TournamentFactory.Create(
            tournamentType: TournamentType.FromName(type),
            startDate: new DateOnly(2027, 3, 6),
            endDate: new DateOnly(2027, 3, 7),
            seasonId: season.Id,
            status: TournamentStatus.FromName(status),
            finalsRatio: (decimal?)ratio);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.Value.MissingFinalsRatio.ShouldBe(expected);
    }

    [Fact(DisplayName = "HandleAsync sets LogoUrl when tournament has a logo")]
    public async Task HandleAsync_ShouldSetLogoUrl_WhenTournamentHasLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var logo = Neba.TestFactory.Storage.StoredFileFactory.Create(
            container: "logos",
            path: "tournaments/neba-singles.jpg");
        var tournament = TournamentFactory.Create(seasonId: season.Id, logo: logo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var expectedUri = new Uri("https://storage.example.com/logos/tournaments/neba-singles.jpg");
        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        fileStorageMock
            .Setup(s => s.GetBlobUri("logos", "tournaments/neba-singles.jpg"))
            .Returns(expectedUri);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.LogoUrl.ShouldBe(expectedUri);
    }

    [Fact(DisplayName = "HandleAsync uses the title sponsor's logo when the tournament has no logo of its own")]
    public async Task HandleAsync_ShouldUseTitleSponsorLogo_WhenTournamentHasNoLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var sponsorLogo = Neba.TestFactory.Storage.StoredFileFactory.Create(
            container: "sponsor-logos", path: "sponsors/title-sponsor.jpg");
        var titleSponsor = SponsorFactory.Create(logo: sponsorLogo);
        await _dbContext.Sponsors.AddAsync(titleSponsor, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        tournament.AddSponsor(titleSponsor.Id, titleSponsor: true, sponsorshipAmount: 1000m);
        await _dbContext.SaveChangesAsync(ct);

        var expectedUri = new Uri("https://storage.example.com/sponsor-logos/sponsors/title-sponsor.jpg");
        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        fileStorageMock
            .Setup(s => s.GetBlobUri("sponsor-logos", "sponsors/title-sponsor.jpg"))
            .Returns(expectedUri);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.LogoUrl.ShouldBe(expectedUri);
    }

    [Fact(DisplayName = "HandleAsync prefers the tournament's own logo over the title sponsor's logo when both are present")]
    public async Task HandleAsync_ShouldPreferTournamentLogo_OverTitleSponsorLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var sponsorLogo = Neba.TestFactory.Storage.StoredFileFactory.Create(
            container: "sponsor-logos", path: "sponsors/title-sponsor.jpg");
        var titleSponsor = SponsorFactory.Create(logo: sponsorLogo);
        await _dbContext.Sponsors.AddAsync(titleSponsor, ct);

        var tournamentLogo = Neba.TestFactory.Storage.StoredFileFactory.Create(
            container: "logos", path: "tournaments/neba-singles.jpg");
        var tournament = TournamentFactory.Create(seasonId: season.Id, logo: tournamentLogo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        tournament.AddSponsor(titleSponsor.Id, titleSponsor: true, sponsorshipAmount: 1000m);
        await _dbContext.SaveChangesAsync(ct);

        var expectedUri = new Uri("https://storage.example.com/logos/tournaments/neba-singles.jpg");
        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        fileStorageMock
            .Setup(s => s.GetBlobUri("logos", "tournaments/neba-singles.jpg"))
            .Returns(expectedUri);
        fileStorageMock
            .Setup(s => s.GetBlobUri("sponsor-logos", "sponsors/title-sponsor.jpg"))
            .Returns(new Uri("https://storage.example.com/sponsor-logos/sponsors/title-sponsor.jpg"));
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.LogoUrl.ShouldBe(expectedUri);
    }

    [Fact(DisplayName = "HandleAsync does not use a non-title sponsor's logo when the tournament has no logo")]
    public async Task HandleAsync_ShouldNotUseNonTitleSponsorLogo_WhenTournamentHasNoLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var sponsorLogo = Neba.TestFactory.Storage.StoredFileFactory.Create(
            container: "sponsor-logos", path: "sponsors/regular-sponsor.jpg");
        var regularSponsor = SponsorFactory.Create(logo: sponsorLogo);
        await _dbContext.Sponsors.AddAsync(regularSponsor, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        tournament.AddSponsor(regularSponsor.Id, titleSponsor: false, sponsorshipAmount: 100m);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        fileStorageMock
            .Setup(s => s.GetBlobUri("sponsor-logos", "sponsors/regular-sponsor.jpg"))
            .Returns(new Uri("https://storage.example.com/sponsor-logos/sponsors/regular-sponsor.jpg"));
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.LogoUrl.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync leaves raw logo fields null when the display logo comes from the title sponsor")]
    public async Task HandleAsync_ShouldLeaveRawLogoFieldsNull_WhenDisplayLogoComesFromTitleSponsor()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var sponsorLogo = Neba.TestFactory.Storage.StoredFileFactory.Create(
            container: "sponsor-logos", path: "sponsors/title-sponsor.jpg");
        var titleSponsor = SponsorFactory.Create(logo: sponsorLogo);
        await _dbContext.Sponsors.AddAsync(titleSponsor, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        tournament.AddSponsor(titleSponsor.Id, titleSponsor: true, sponsorshipAmount: 1000m);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        fileStorageMock
            .Setup(s => s.GetBlobUri("sponsor-logos", "sponsors/title-sponsor.jpg"))
            .Returns(new Uri("https://storage.example.com/sponsor-logos/sponsors/title-sponsor.jpg"));
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.LogoUrl.ShouldNotBeNull();
        result.Value.LogoContainer.ShouldBeNull();
        result.Value.LogoPath.ShouldBeNull();
        result.Value.LogoContentType.ShouldBeNull();
        result.Value.LogoSizeInBytes.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync includes raw logo fields when caller has the tournament management permission")]
    public async Task HandleAsync_ShouldIncludeRawLogoFields_WhenCallerHasManagementPermission()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var logo = Neba.TestFactory.Storage.StoredFileFactory.Create(
            container: "logos", path: "tournaments/neba-singles.jpg", contentType: "image/jpeg", sizeInBytes: 4096);
        var tournament = TournamentFactory.Create(seasonId: season.Id, logo: logo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        fileStorageMock.Setup(s => s.GetBlobUri("logos", "tournaments/neba-singles.jpg")).Returns(new Uri("https://storage.example.com/logo.jpg"));
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.LogoContainer.ShouldBe("logos");
        result.Value.LogoPath.ShouldBe("tournaments/neba-singles.jpg");
        result.Value.LogoContentType.ShouldBe("image/jpeg");
        result.Value.LogoSizeInBytes.ShouldBe(4096);
    }

    [Fact(DisplayName = "HandleAsync omits raw logo fields when caller lacks the tournament management permission")]
    public async Task HandleAsync_ShouldOmitRawLogoFields_WhenCallerLacksManagementPermission()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var logo = Neba.TestFactory.Storage.StoredFileFactory.Create(
            container: "logos", path: "tournaments/neba-singles.jpg");
        var tournament = TournamentFactory.Create(seasonId: season.Id, logo: logo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        fileStorageMock.Setup(s => s.GetBlobUri("logos", "tournaments/neba-singles.jpg")).Returns(new Uri("https://storage.example.com/logo.jpg"));
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.LogoContainer.ShouldBeNull();
        result.Value.LogoPath.ShouldBeNull();
        result.Value.LogoContentType.ShouldBeNull();
        result.Value.LogoSizeInBytes.ShouldBeNull();
        result.Value.LogoUrl.ShouldNotBeNull();
    }

    [Fact(DisplayName = "HandleAsync includes the bowling center's certification number when caller has the tournament management permission")]
    public async Task HandleAsync_ShouldIncludeBowlingCenterCertificationNumber_WhenCallerHasManagementPermission()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var bowlingCenter = Neba.TestFactory.BowlingCenters.BowlingCenterFactory.Create();
        await _dbContext.BowlingCenters.AddAsync(bowlingCenter, ct);

        var tournament = TournamentFactory.Create(bowlingCenterId: bowlingCenter.CertificationNumber, seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.BowlingCenter.ShouldNotBeNull();
        result.Value.BowlingCenter.CertificationNumber.ShouldBe(bowlingCenter.CertificationNumber.Value);
    }

    [Fact(DisplayName = "HandleAsync includes the bowling center's certification number even when caller lacks the tournament management permission, since it is not sensitive data")]
    public async Task HandleAsync_ShouldIncludeBowlingCenterCertificationNumber_WhenCallerLacksManagementPermission()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var bowlingCenter = Neba.TestFactory.BowlingCenters.BowlingCenterFactory.Create();
        await _dbContext.BowlingCenters.AddAsync(bowlingCenter, ct);

        var tournament = TournamentFactory.Create(bowlingCenterId: bowlingCenter.CertificationNumber, seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.BowlingCenter.ShouldNotBeNull();
        result.Value.BowlingCenter.CertificationNumber.ShouldBe(bowlingCenter.CertificationNumber.Value);
    }

    [Fact(DisplayName = "HandleAsync returns published articles with title and slug when tournament has articles")]
    public async Task HandleAsync_ShouldReturnPublishedArticles_WhenTournamentHasArticles()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var published = ArticleFactory.Create(
            title: "NEBA Singles Recap",
            slug: "neba-singles-recap",
            publicationStatus: PublicationStatus.Published,
            tournamentId: tournament.Id);
        var draft = ArticleFactory.Create(
            slug: "draft-article",
            publicationStatus: PublicationStatus.Draft,
            tournamentId: tournament.Id);
        await _dbContext.Articles.AddRangeAsync([published, draft], ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Articles.ShouldHaveSingleItem();
        var article = result.Value.Articles.Single();
        article.Title.ShouldBe("NEBA Singles Recap");
        article.Slug.ShouldBe("neba-singles-recap");
    }

    [Fact(DisplayName = "HandleAsync excludes draft articles when tournament has only draft articles")]
    public async Task HandleAsync_ShouldExcludeDraftArticles_WhenTournamentHasOnlyDraftArticles()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var draft = ArticleFactory.Create(
            publicationStatus: PublicationStatus.Draft,
            tournamentId: tournament.Id);
        await _dbContext.Articles.AddAsync(draft, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Articles.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync returns oil patterns with round names when tournament has oil patterns")]
    public async Task HandleAsync_ShouldReturnOilPatternsWithRoundNames_WhenTournamentHasOilPatterns()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var oilPattern = OilPatternFactory.Create(name: "Dragon", length: 40);
        await _dbContext.OilPatterns.AddAsync(oilPattern, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        tournament.AddOilPattern(oilPattern.Id, TournamentRound.Qualifying, TournamentRound.StepLadder);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.OilPatterns.ShouldHaveSingleItem();
        var pattern = result.Value.OilPatterns.Single();
        pattern.Name.ShouldBe("Dragon");
        pattern.Length.ShouldBe(40);
        pattern.TournamentRounds.ShouldBe(["Qualifying", "Step Ladder"], ignoreOrder: true);
    }

    [Fact(DisplayName = "HandleAsync maps sponsor ID, title sponsor flag, and sponsorship amount when tournament has a sponsor")]
    public async Task HandleAsync_ShouldMapSponsorIdTitleSponsorAndSponsorshipAmount_WhenTournamentHasSponsor()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var sponsor = SponsorFactory.Create();
        await _dbContext.Sponsors.AddAsync(sponsor, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        tournament.AddSponsor(sponsor.Id, titleSponsor: true, sponsorshipAmount: 1234.56m);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Sponsors.ShouldHaveSingleItem();
        var mappedSponsor = result.Value.Sponsors.Single();
        mappedSponsor.SponsorId.ShouldBe(sponsor.Id);
        mappedSponsor.TitleSponsor.ShouldBeTrue();
        mappedSponsor.SponsorshipAmount.ShouldBe(1234.56m);
    }

    [Fact(DisplayName = "HandleAsync orders sponsors with the title sponsor first, then alphabetically by name")]
    public async Task HandleAsync_ShouldOrderSponsors_WithTitleSponsorFirstThenAlphabeticalByName()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var zetaSponsor = SponsorFactory.Create(name: "Zeta Bowling", slug: "zeta-bowling");
        var alphaSponsor = SponsorFactory.Create(name: "Alpha Lanes", slug: "alpha-lanes");
        var titleSponsor = SponsorFactory.Create(name: "Mid Title Sponsor", slug: "mid-title-sponsor");
        await _dbContext.Sponsors.AddRangeAsync([zetaSponsor, alphaSponsor, titleSponsor], ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        tournament.AddSponsor(zetaSponsor.Id, titleSponsor: false, sponsorshipAmount: 100m);
        tournament.AddSponsor(alphaSponsor.Id, titleSponsor: false, sponsorshipAmount: 100m);
        tournament.AddSponsor(titleSponsor.Id, titleSponsor: true, sponsorshipAmount: 5000m);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Sponsors.Select(s => s.Name).ShouldBe(["Mid Title Sponsor", "Alpha Lanes", "Zeta Bowling"]);
    }

    [Fact(DisplayName = "HandleAsync merges results and winners from both historical and recorded data for the same tournament")]
    public async Task HandleAsync_ShouldMergeResultsAndWinners_ForBothHistoricalAndRecordedData()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var historicalBowler = BowlerFactory.Create(name: NameFactory.Create("Alice", "Historical"));
        var recordedBowler = BowlerFactory.Create(name: NameFactory.Create("Bob", "Recorded"));
        await _dbContext.Bowlers.AddRangeAsync([historicalBowler, recordedBowler], ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        await _dbContext.HistoricalTournamentResults.AddAsync(new HistoricalTournamentResult
        {
            Bowler = historicalBowler,
            Tournament = tournament,
            Place = 1,
            PrizeMoney = 500m,
            Points = 100,
        }, ct);
        await _dbContext.HistoricalTournamentChampions.AddAsync(new HistoricalTournamentChampion
        {
            Bowler = historicalBowler,
            Tournament = tournament
        }, ct);

        tournament.CompleteTournament(entryCount: 100);
        tournament.AddResult(recordedBowler.Id, place: 2, prizeMoney: 250m, points: 50);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Winners.ShouldContain(historicalBowler.Name);
        result.Value.Results.Select(r => r.BowlerName).ShouldBe([historicalBowler.Name, recordedBowler.Name]);
        result.Value.Results.Single(r => r.BowlerName == recordedBowler.Name).SideCutName.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync maps a non-positive Place to null for cancelled or truncated events")]
    public async Task HandleAsync_ShouldMapNonPositivePlaceToNull_ForCancelledOrTruncatedEvents()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var historicalBowler = BowlerFactory.Create(name: NameFactory.Create("Alice", "Historical"));
        await _dbContext.Bowlers.AddAsync(historicalBowler, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        await _dbContext.HistoricalTournamentResults.AddAsync(new HistoricalTournamentResult
        {
            Bowler = historicalBowler,
            Tournament = tournament,
            Place = -1,
            PrizeMoney = 0m,
            Points = 25,
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Results.Single(r => r.BowlerName == historicalBowler.Name).Place.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync prefers the historical entry count over the recorded result count when both are present")]
    public async Task HandleAsync_ShouldPreferHistoricalEntryCount_WhenBothHistoricalAndRecordedDataArePresent()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var recordedBowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(recordedBowler, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        await _dbContext.HistoricalTournamentEntries.AddAsync(new HistoricalTournamentEntry
        {
            Tournament = tournament,
            Entries = 64,
        }, ct);

        tournament.CompleteTournament(entryCount: 100);
        tournament.AddResult(recordedBowler.Id, place: 1, prizeMoney: 500m, points: 50);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.EntryCount.ShouldBe(64);
    }

    [Fact(DisplayName = "HandleAsync derives entry count from distinct squad/bowler pairs divided by team size when no historical entry count exists")]
    public async Task HandleAsync_ShouldDeriveEntryCountFromSquadEntries_WhenNoHistoricalEntryCountExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var firstBowler = BowlerFactory.Create();
        var secondBowler = BowlerFactory.Create();
        var thirdBowler = BowlerFactory.Create();
        var fourthBowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddRangeAsync([firstBowler, secondBowler, thirdBowler, fourthBowler], ct);

        var squadStub = SquadFactory.Create();
        var tournament = TournamentFactory.Create(
tournamentType: TournamentType.Doubles, seasonId: season.Id, squads: [squadStub]);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        var squad = tournament.Squads.Single();

        // Two games bowled by the same doubles team on the same squad must not double-count that
        // team's entry - distinct (SquadId, BowlerId) pairs, not raw SquadScore rows, is the count.
        await _dbContext.SquadScores.AddRangeAsync(
        [
            SquadScoreFactory.Create(squadId: squad.Id, bowlerId: firstBowler.Id, gameNumber: 1),
            SquadScoreFactory.Create(squadId: squad.Id, bowlerId: firstBowler.Id, gameNumber: 2),
            SquadScoreFactory.Create(squadId: squad.Id, bowlerId: secondBowler.Id, gameNumber: 1),
            SquadScoreFactory.Create(squadId: squad.Id, bowlerId: secondBowler.Id, gameNumber: 2),
            SquadScoreFactory.Create(squadId: squad.Id, bowlerId: thirdBowler.Id, gameNumber: 1),
            SquadScoreFactory.Create(squadId: squad.Id, bowlerId: fourthBowler.Id, gameNumber: 1),
        ], ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        // 4 distinct (SquadId, BowlerId) pairs / TeamSize (2 for Doubles) = 2 team entries
        result.Value.EntryCount.ShouldBe(2);
    }

    private async Task<Tournament> SeedTournamentWithOilPatternAsync(DateTimeOffset? oilPatternRevealDateTime, CancellationToken ct)
    {
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var oilPattern = OilPatternFactory.Create(name: "Dragon", volume: 22.5m, leftRatio: 4.0m, rightRatio: 6.0m);
        await _dbContext.OilPatterns.AddAsync(oilPattern, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id, oilPatternRevealDateTime: oilPatternRevealDateTime);
        tournament.AddOilPattern(oilPattern.Id, TournamentRound.Qualifying);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        return tournament;
    }

    [Fact(DisplayName = "HandleAsync returns reduced oil pattern info and no reveal date when caller is anonymous and reveal date is in the future")]
    public async Task HandleAsync_ShouldReturnReducedOilPatternInfoAndNoRevealDate_WhenCallerIsAnonymousAndRevealDateIsInFuture()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var revealAt = now.AddDays(5);
        var tournament = await SeedTournamentWithOilPatternAsync(revealAt, ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.OilPatterns.ShouldBeEmpty();
        result.Value.OilPatternRevealDateTime.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync returns reduced oil pattern info but the reveal date when caller is authenticated without the Set Lane Pattern permission and reveal date is in the future")]
    public async Task HandleAsync_ShouldReturnReducedOilPatternInfoButRevealDate_WhenCallerIsAuthenticatedWithoutLanePatternPermissionAndRevealDateIsInFuture()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var revealAt = now.AddDays(5);
        var tournament = await SeedTournamentWithOilPatternAsync(revealAt, ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.OilPatterns.ShouldBeEmpty();
        result.Value.OilPatternRevealDateTime.ShouldBe(revealAt);
    }

    [Fact(DisplayName = "HandleAsync returns full oil pattern info when caller has the Set Lane Pattern permission, even before the reveal date")]
    public async Task HandleAsync_ShouldReturnFullOilPatternInfo_WhenCallerHasLanePatternPermissionBeforeRevealDate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var revealAt = now.AddDays(5);
        var tournament = await SeedTournamentWithOilPatternAsync(revealAt, ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.OilPatterns.ShouldHaveSingleItem();
        var pattern = result.Value.OilPatterns.Single();
        pattern.Volume.ShouldBe(22.5m);
        pattern.LeftRatio.ShouldBe(4.0m);
        pattern.RightRatio.ShouldBe(6.0m);
        result.Value.OilPatternRevealDateTime.ShouldBe(revealAt);
    }

    [Fact(DisplayName = "HandleAsync returns full oil pattern info when the reveal date has passed, regardless of caller")]
    public async Task HandleAsync_ShouldReturnFullOilPatternInfo_WhenRevealDateHasPassed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var tournament = await SeedTournamentWithOilPatternAsync(now.AddDays(-1), ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.OilPatterns.ShouldHaveSingleItem();
        result.Value.OilPatternRevealDateTime.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync returns full oil pattern info when caller is anonymous and no reveal date is set")]
    public async Task HandleAsync_ShouldReturnFullOilPatternInfo_WhenCallerIsAnonymousAndNoRevealDateIsSet()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentWithOilPatternAsync(null, ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.OilPatterns.ShouldHaveSingleItem();
        result.Value.OilPatternRevealDateTime.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync sets Series for a Series Stage tournament and leaves it null for any other")]
    public async Task HandleAsync_ShouldSetSeries_OnlyForSeriesStageTournaments()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await Neba.Api.Tests.Features.Series.SeriesSeed.AddSeasonAsync(_dbContext, 2025, ct);
        var series = await Neba.Api.Tests.Features.Series.SeriesSeed.AddSeriesAsync(_dbContext, season, new DateOnly(2025, 2, 1), ct, name: "VH");
        var loner = await Neba.Api.Tests.Features.Series.SeriesSeed.AddTournamentAsync(_dbContext, season, "Loner", new DateOnly(2025, 11, 1), null, ct);
        var stageTournamentId = series.Stages.First(stage => stage.Kind == Neba.Api.Features.Series.Domain.StageKind.Survivor).TournamentId;

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var stage = await handler.HandleAsync(
            new GetTournamentQuery { Id = stageTournamentId, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);
        var other = await handler.HandleAsync(
            new GetTournamentQuery { Id = loner.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        stage.Value.Series.ShouldNotBeNull();
        stage.Value.Series.SeriesId.ShouldBe(series.Id);
        stage.Value.Series.Kind.ShouldBe("Survivor");
        stage.Value.Series.AdvancingCount.ShouldBe(20);
        other.Value.Series.ShouldBeNull();
    }

    [Theory(DisplayName = "HandleAsync hides an unrevealed pattern, shows its categories and tells only a manager it is chosen")]
    [InlineData(false, false, TestDisplayName = "Public")]
    [InlineData(true, true, TestDisplayName = "Manager")]
    public async Task HandleAsync_ShouldHideUnrevealedPattern_WhenCallerMayNotSetLanePattern(bool isManager, bool expectedHasOilPattern)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var tournament = await SeedTournamentWithOilPatternAsync(now.AddDays(5), ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new GetTournamentQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object), new TournamentEntryCountReader(_dbContext));

        // Act
        var result = await handler.HandleAsync(
            new GetTournamentQuery { Id = tournament.Id, CallerIsAuthenticated = isManager, CallerHasTournamentManagementPermission = isManager, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.Value.OilPatterns.ShouldBeEmpty();
        result.Value.HasOilPattern.ShouldBe(expectedHasOilPattern);
        result.Value.PatternLengthCategory.ShouldBe(PatternLengthCategory.FromLength(OilPatternFactory.ValidLength).Name);
        result.Value.PatternRatioCategory.ShouldBe(PatternRatioCategory.FromRatio(6.0m).Name);
    }
}