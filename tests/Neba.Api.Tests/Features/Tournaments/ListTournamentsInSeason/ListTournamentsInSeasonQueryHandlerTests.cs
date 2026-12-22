using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Database.Entities;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListTournamentsInSeason;
using Neba.Api.Storage;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Storage;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListTournamentsInSeason;

[IntegrationTest]
[Component("Tournaments")]
public sealed class ListTournamentsInSeasonQueryHandlerTests(AppDbContextFixture fixture)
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

    [Fact(DisplayName = "HandleAsync returns the defending teams and team size of each tournament")]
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
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false },
            ct);

        // Assert
        var currentDto = result.Single(dto => dto.Name == "Doubles 2027");
        currentDto.TeamSize.ShouldBe(2);
        currentDto.DefendingChampions.Count.ShouldBe(2);
        var first = currentDto.DefendingChampions.First();
        first.TournamentName.ShouldBe("Doubles 2026");
        first.SourceTruncated.ShouldBeTrue();
        first.Undefended.ShouldBeFalse();
        first.Champions.Count.ShouldBe(2);
        var second = currentDto.DefendingChampions.Last();
        second.TournamentName.ShouldBe("Doubles 2025");
        second.Undefended.ShouldBeTrue();

        result.Single(dto => dto.Name == "Doubles 2026").DefendingChampions.ShouldHaveSingleItem().TournamentName.ShouldBe("Doubles 2025");
        result.Single(dto => dto.Name == "Doubles 2025").DefendingChampions.ShouldBeEmpty();
        var singles = result.Single(dto => dto.Name == "Singles 2027");
        singles.TeamSize.ShouldBe(1);
        singles.DefendingChampions.ShouldBeEmpty();

        result.Single(dto => dto.Name == "Doubles 2025").NextTournamentId.ShouldBe(truncated.Id);
        result.Single(dto => dto.Name == "Doubles 2026").NextTournamentId.ShouldBe(current.Id);
        currentDto.NextTournamentId.ShouldBeNull();
        singles.NextTournamentId.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync sets Series for a tournament that is a Series Stage and leaves it null for the others")]
    public async Task HandleAsync_ShouldSetSeries_OnlyForSeriesStageTournaments()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await Neba.Api.Tests.Features.Series.SeriesSeed.AddSeasonAsync(_dbContext, 2025, ct);
        var series = await Neba.Api.Tests.Features.Series.SeriesSeed.AddSeriesAsync(_dbContext, season, new DateOnly(2025, 2, 1), ct, name: "VH");
        var loner = await Neba.Api.Tests.Features.Series.SeriesSeed.AddTournamentAsync(_dbContext, season, "Loner", new DateOnly(2025, 11, 1), null, ct);
        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.Count.ShouldBe(4);
        result.Single(dto => dto.Id == loner.Id).Series.ShouldBeNull();
        var stageDtos = result.Where(dto => dto.Series is not null).ToList();
        stageDtos.Count.ShouldBe(3);
        stageDtos.ShouldAllBe(dto => dto.Series!.SeriesId == series.Id && dto.Series.Name == "VH");
        stageDtos.Select(dto => dto.Series!.Kind).ShouldBe(["Qualifying", "Survivor", "Placement"], ignoreOrder: true);
    }

    [Fact(DisplayName = "HandleAsync returns empty collection when no tournaments exist for season")]
    public async Task HandleAsync_ShouldReturnEmpty_WhenNoTournamentsExistForSeason()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true },
            ct);

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync returns only tournaments for the specified season")]
    public async Task HandleAsync_ShouldReturnOnlyTournamentsForSpecifiedSeason()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seasonA = SeasonFactory.Create();
        var seasonB = SeasonFactory.Create();
        await _dbContext.Seasons.AddRangeAsync([seasonA, seasonB], ct);

        var tournamentA = TournamentFactory.Create(name: "Season A Tournament", seasonId: seasonA.Id);
        var tournamentB = TournamentFactory.Create(name: "Season B Tournament", seasonId: seasonB.Id);
        await _dbContext.Tournaments.AddRangeAsync([tournamentA, tournamentB], ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = seasonA.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem();
        result.Single().Name.ShouldBe("Season A Tournament");
    }

    [Fact(DisplayName = "HandleAsync returns tournament with correct fields when tournament exists")]
    public async Task HandleAsync_ShouldReturnTournament_WithCorrectFields()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create(description: "2025 Season");
        await _dbContext.Seasons.AddAsync(season, ct);

        var tournament = TournamentFactory.Create(
            name: "NEBA Singles 2025",
            startDate: new DateOnly(2025, 10, 4),
            endDate: new DateOnly(2025, 10, 5),
            statsEligible: true,
            seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem();
        var dto = result.Single();
        dto.Id.ShouldBe(tournament.Id);
        dto.Name.ShouldBe("NEBA Singles 2025");
        dto.Season.Description.ShouldBe("2025 Season");
        dto.StatsEligible.ShouldBeTrue();
        dto.Winners.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync reports a tournament that does not count toward season stats")]
    public async Task HandleAsync_ShouldReportStatsEligibility()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.Tournaments.AddAsync(TournamentFactory.Create(statsEligible: false, seasonId: season.Id), ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem().StatsEligible.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync sets LogoUrl when tournament has a logo")]
    public async Task HandleAsync_ShouldSetLogoUrl_WhenTournamentHasLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var logo = StoredFileFactory.Create(container: "logos", path: "tournaments/neba-singles.jpg");
        var tournament = TournamentFactory.Create(seasonId: season.Id, logo: logo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var expectedUri = new Uri("https://storage.example.com/logos/tournaments/neba-singles.jpg");
        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        fileStorageMock
            .Setup(s => s.GetBlobUri("logos", "tournaments/neba-singles.jpg"))
            .Returns(expectedUri);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem();
        result.Single().LogoUrl.ShouldBe(expectedUri);
    }

    [Fact(DisplayName = "HandleAsync uses the title sponsor's logo when the tournament has no logo of its own")]
    public async Task HandleAsync_ShouldUseTitleSponsorLogo_WhenTournamentHasNoLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var sponsorLogo = StoredFileFactory.Create(container: "sponsor-logos", path: "sponsors/title-sponsor.jpg");
        var titleSponsor = Neba.TestFactory.Sponsors.SponsorFactory.Create(logo: sponsorLogo);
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
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem();
        result.Single().LogoUrl.ShouldBe(expectedUri);
    }

    [Fact(DisplayName = "HandleAsync prefers the tournament's own logo over the title sponsor's logo when both are present")]
    public async Task HandleAsync_ShouldPreferTournamentLogo_OverTitleSponsorLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var sponsorLogo = StoredFileFactory.Create(container: "sponsor-logos", path: "sponsors/title-sponsor.jpg");
        var titleSponsor = Neba.TestFactory.Sponsors.SponsorFactory.Create(logo: sponsorLogo);
        await _dbContext.Sponsors.AddAsync(titleSponsor, ct);

        var tournamentLogo = StoredFileFactory.Create(container: "logos", path: "tournaments/neba-singles.jpg");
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
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem();
        result.Single().LogoUrl.ShouldBe(expectedUri);
    }

    [Fact(DisplayName = "HandleAsync does not use a non-title sponsor's logo when the tournament has no logo")]
    public async Task HandleAsync_ShouldNotUseNonTitleSponsorLogo_WhenTournamentHasNoLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var sponsorLogo = StoredFileFactory.Create(container: "sponsor-logos", path: "sponsors/regular-sponsor.jpg");
        var regularSponsor = Neba.TestFactory.Sponsors.SponsorFactory.Create(logo: sponsorLogo);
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
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem();
        result.Single().LogoUrl.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync lists the title sponsor first regardless of sponsorship amount")]
    public async Task HandleAsync_ShouldListTitleSponsorFirst_WhenAnotherSponsorGaveMore()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var titleSponsor = Neba.TestFactory.Sponsors.SponsorFactory.Create(name: "Title Sponsor", slug: "title-sponsor");
        var otherSponsor = Neba.TestFactory.Sponsors.SponsorFactory.Create(name: "Other Sponsor", slug: "other-sponsor");
        await _dbContext.Sponsors.AddRangeAsync([otherSponsor, titleSponsor], ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        tournament.AddSponsor(otherSponsor.Id, titleSponsor: false, sponsorshipAmount: 1500m);
        tournament.AddSponsor(titleSponsor.Id, titleSponsor: true, sponsorshipAmount: 100m);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.Single().Sponsors.First().Name.ShouldBe("Title Sponsor");
    }

    [Fact(DisplayName = "HandleAsync returns oil patterns with round names when tournament has oil patterns")]
    public async Task HandleAsync_ShouldReturnOilPatternsWithRoundNames_WhenTournamentHasOilPatterns()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var oilPattern = OilPatternFactory.Create(name: "Chameleon", length: 37);
        await _dbContext.OilPatterns.AddAsync(oilPattern, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        tournament.AddOilPattern(oilPattern.Id, TournamentRound.Qualifying, TournamentRound.MatchPlay);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem();
        var pattern = result.Single().OilPatterns.Single();
        pattern.Name.ShouldBe("Chameleon");
        pattern.Length.ShouldBe(37);
        pattern.TournamentRounds.ShouldBe(["Qualifying", "Match Play"], ignoreOrder: true);
    }

    private async Task<Season> SeedSeasonWithTournamentsAsync(DateTimeOffset? revealedTournamentRevealDate, DateTimeOffset? gatedTournamentRevealDate, CancellationToken ct)
    {
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var revealedOilPattern = OilPatternFactory.Create(name: "Revealed Pattern", volume: 20m, leftRatio: 3m, rightRatio: 3m);
        var gatedOilPattern = OilPatternFactory.Create(name: "Gated Pattern", volume: 22.5m, leftRatio: 4.0m, rightRatio: 6.0m);
        await _dbContext.OilPatterns.AddRangeAsync([revealedOilPattern, gatedOilPattern], ct);

        var revealedTournament = TournamentFactory.Create(name: "Revealed Tournament", seasonId: season.Id, oilPatternRevealDateTime: revealedTournamentRevealDate);
        revealedTournament.AddOilPattern(revealedOilPattern.Id, TournamentRound.Qualifying);

        var gatedTournament = TournamentFactory.Create(name: "Gated Tournament", seasonId: season.Id, oilPatternRevealDateTime: gatedTournamentRevealDate);
        gatedTournament.AddOilPattern(gatedOilPattern.Id, TournamentRound.Qualifying);

        await _dbContext.Tournaments.AddRangeAsync([revealedTournament, gatedTournament], ct);
        await _dbContext.SaveChangesAsync(ct);

        return season;
    }

    [Fact(DisplayName = "HandleAsync returns reduced oil pattern info and no reveal date per-row when caller is anonymous")]
    public async Task HandleAsync_ShouldReturnReducedOilPatternInfoAndNoRevealDatePerRow_WhenCallerIsAnonymous()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var season = await SeedSeasonWithTournamentsAsync(now.AddDays(-1), now.AddDays(5), ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        var revealed = result.Single(t => t.Name == "Revealed Tournament");
        revealed.OilPatterns.ShouldHaveSingleItem();
        revealed.OilPatternRevealDateTime.ShouldBeNull();

        var gated = result.Single(t => t.Name == "Gated Tournament");
        gated.OilPatterns.ShouldBeEmpty();
        gated.OilPatternRevealDateTime.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync returns reduced oil pattern info but the reveal date when caller is authenticated without the Set Lane Pattern permission")]
    public async Task HandleAsync_ShouldReturnReducedOilPatternInfoButRevealDate_WhenCallerIsAuthenticatedWithoutLanePatternPermission()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var gatedRevealAt = now.AddDays(5);
        var season = await SeedSeasonWithTournamentsAsync(now.AddDays(-1), gatedRevealAt, ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        var gated = result.Single(t => t.Name == "Gated Tournament");
        gated.OilPatterns.ShouldBeEmpty();
        gated.OilPatternRevealDateTime.ShouldBe(gatedRevealAt);
    }

    [Fact(DisplayName = "HandleAsync hides an unrevealed pattern from a manager but still shows its categories")]
    public async Task HandleAsync_ShouldHideUnrevealedPattern_WhenManagerMayNotSetLanePattern()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var season = await SeedSeasonWithTournamentsAsync(now.AddDays(-1), now.AddDays(5), ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = false }, ct);

        // Assert
        var gated = result.Single(t => t.Name == "Gated Tournament");
        gated.OilPatterns.ShouldBeEmpty();
        gated.PatternLengthCategory.ShouldBe(PatternLengthCategory.FromLength(OilPatternFactory.ValidLength).Name);
        gated.PatternRatioCategory.ShouldBe(PatternRatioCategory.FromRatio(6.0m).Name);
    }

    [Fact(DisplayName = "HandleAsync returns full oil pattern info when caller has the Set Lane Pattern permission, even before the reveal date")]
    public async Task HandleAsync_ShouldReturnFullOilPatternInfo_WhenCallerHasLanePatternPermissionBeforeRevealDate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var gatedRevealAt = now.AddDays(5);
        var season = await SeedSeasonWithTournamentsAsync(now.AddDays(-1), gatedRevealAt, ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        var gated = result.Single(t => t.Name == "Gated Tournament");
        gated.OilPatterns.ShouldHaveSingleItem();
        gated.OilPatternRevealDateTime.ShouldBe(gatedRevealAt);
    }

    [Fact(DisplayName = "HandleAsync returns full oil pattern info when the reveal date has passed, regardless of caller")]
    public async Task HandleAsync_ShouldReturnFullOilPatternInfo_WhenRevealDateHasPassed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.TruncateToMicroseconds();
        var season = await SeedSeasonWithTournamentsAsync(now.AddDays(-5), now.AddDays(-1), ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, new FakeTimeProvider(now), new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        var gated = result.Single(t => t.Name == "Gated Tournament");
        gated.OilPatterns.ShouldHaveSingleItem();
        gated.OilPatternRevealDateTime.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync includes winner when tournament has a recorded result with place one")]
    public async Task HandleAsync_ShouldIncludeWinner_WhenTournamentHasRecordedResultWithPlaceOne()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var bowler = BowlerFactory.Create(name: NameFactory.Create("Bob", "Recorded"));
        await _dbContext.Bowlers.AddAsync(bowler, ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        tournament.CompleteTournament(entryCount: 100);
        tournament.AddResult(bowler.Id, place: 1, prizeMoney: 500m, points: 100);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem();
        result.Single().Winners.ShouldContain(bowler.Name);
    }

    [Fact(DisplayName = "HandleAsync merges winners from both historical and recorded data for the same tournament")]
    public async Task HandleAsync_ShouldMergeWinners_ForBothHistoricalAndRecordedData()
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

        await _dbContext.HistoricalTournamentChampions.AddAsync(new HistoricalTournamentChampion
        {
            Bowler = historicalBowler,
            Tournament = tournament
        }, ct);

        tournament.CompleteTournament(entryCount: 100);
        tournament.AddResult(recordedBowler.Id, place: 1, prizeMoney: 500m, points: 100);
        await _dbContext.SaveChangesAsync(ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true }, ct);

        // Assert
        result.ShouldHaveSingleItem();
        var winners = result.Single().Winners;
        winners.ShouldContain(historicalBowler.Name);
        winners.ShouldContain(recordedBowler.Name);
    }

    [Fact(DisplayName = "HandleAsync returns full oil pattern info when caller is anonymous and no reveal date is set")]
    public async Task HandleAsync_ShouldReturnFullOilPatternInfo_WhenCallerIsAnonymousAndNoRevealDateIsSet()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await SeedSeasonWithTournamentsAsync(null, null, ct);

        var fileStorageMock = new Mock<IFileStorageService>(MockBehavior.Strict);
        var handler = new ListTournamentsInSeasonQueryHandler(_dbContext, fileStorageMock.Object, TimeProvider.System, new DefendingTeamsReader(_dbContext), new TournamentSeriesReader(_dbContext, fileStorageMock.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery { SeasonId = season.Id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false }, ct);

        // Assert
        result.ShouldAllBe(t => t.OilPatterns.Count == 1);
        result.ShouldAllBe(t => t.OilPatternRevealDateTime == null);
    }
}