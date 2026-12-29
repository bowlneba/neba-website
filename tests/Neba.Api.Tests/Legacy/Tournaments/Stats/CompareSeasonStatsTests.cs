using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FeatureManagement;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Tournaments.Stats;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Series;
using Neba.TestFactory.Stats;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Legacy.Tournaments.Stats;

[IntegrationTest]
[Component("Legacy")]
public sealed class CompareSeasonStatsTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 3, 7);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season = SeasonFactory.Create(startDate: new(2026, 1, 1), endDate: new(2026, 12, 31));
    private readonly Bowler _bowler = BowlerFactory.Create(legacyId: 100);
    private Tournament _tournament = null!;

    public async ValueTask InitializeAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        await fixture.ResetAsync();

        _tournament = TournamentFactory.Create(seasonId: _season.Id, startDate: Day, endDate: Day, legacyId: 42);
        _tournament.AddSquad(new DateTimeOffset(Day, new TimeOnly(15, 0), TimeSpan.Zero)).IsError.ShouldBeFalse();
        _tournament.CompleteTournament(entryCount: 100).IsError.ShouldBeFalse();
        _tournament.AddResult(_bowler.Id, place: 1, prizeMoney: 100m, points: 50).IsError.ShouldBeFalse();

        await _dbContext.Seasons.AddAsync(_season, ct);
        await _dbContext.Bowlers.AddAsync(_bowler, ct);
        await _dbContext.Tournaments.AddAsync(_tournament, ct);
        await _dbContext.SquadScores.AddAsync(
            SquadScoreFactory.Create(_tournament.Squads.Single().Id, _bowler.Id, value: 220), ct);
        await _dbContext.SaveChangesAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private SoftwareStats Software(
        IReadOnlyCollection<CupResultRow>? cupResults = null,
        IReadOnlyCollection<QualifyingRow>? otherQualifying = null,
        IReadOnlyDictionary<BowlerId, int>? unmappedBowlers = null,
        int? sideCutRows = null)
        => SoftwareStatsFactory.Create(
            tournaments: [SeasonTournamentFactory.Create(_tournament.Id, Day, Day)],
            qualifying:
            [
                QualifyingRowFactory.Create(_bowler.Id, _tournament.Id, score: 200, games: 1, highGame: 200),
                .. otherQualifying ?? [],
            ],
            cupResults: cupResults,
            unmappedBowlers: unmappedBowlers,
            linkedBowlers: new HashSet<BowlerId> { _bowler.Id },
            sideCutRows: sideCutRows);

    private SeasonStatsComparison CreateComparison(PlacementPlay? softwarePlacement = null, SoftwareStats? old = null)
    {
        var software = new Mock<ISoftwareStatsSource>(MockBehavior.Strict);
        software
            .Setup(s => s.ReadAsync(It.IsAny<Season>(), It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(old ?? Software());
        var features = new Mock<IFeatureManager>(MockBehavior.Strict);
        features.Setup(f => f.IsEnabledAsync(It.IsAny<string>())).ReturnsAsync(false);
        var placement = new Mock<IPlacementPlaySource>(MockBehavior.Strict);
        if (softwarePlacement is not null)
        {
            placement
                .Setup(p => p.ReadAsync(It.IsAny<TournamentId>(), It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(softwarePlacement);
        }

        _dbContext.ChangeTracker.Clear();

        return new SeasonStatsComparison(
            _dbContext,
            new SeasonStatsBuilder(_dbContext, software.Object),
            features.Object,
            placement.Object,
            new WebsitePlacementPlaySource(_dbContext));
    }

    // Stores what the live sources work out, as the stats job would.
    private async Task StoreAsync(int? totalGames = null)
    {
        var ct = TestContext.Current.CancellationToken;
        var software = new Mock<ISoftwareStatsSource>(MockBehavior.Strict);
        software
            .Setup(s => s.ReadAsync(It.IsAny<Season>(), It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Software());
        var result = (await new SeasonStatsBuilder(_dbContext, software.Object)
            .BuildAsync(_season, StatsSources.None, ct)).Results.Single();

        await _dbContext.BowlerSeasonStats.AddAsync(
            BowlerSeasonStatsFactory.Create(
                seasonId: _season.Id,
                bowlerId: _bowler.Id,
                isMember: result.IsMember,
                isRookie: result.IsRookie,
                isSenior: result.IsSenior,
                isSuperSenior: result.IsSuperSenior,
                isWoman: result.IsWoman,
                isYouth: result.IsYouth,
                eligibleTournaments: result.EligibleTournaments,
                totalTournaments: result.TotalTournaments,
                eligibleEntries: result.EligibleEntries,
                totalEntries: result.TotalEntries,
                cashes: result.Cashes,
                finals: result.Finals,
                qualifyingHighGame: result.QualifyingHighGame,
                highBlock: result.HighBlock,
                matchPlayWins: result.MatchPlayWins,
                matchPlayLosses: result.MatchPlayLosses,
                matchPlayGames: result.MatchPlayGames,
                matchPlayPinfall: result.MatchPlayPinfall,
                matchPlayHighGame: result.MatchPlayHighGame,
                totalGames: totalGames ?? result.TotalGames,
                totalPinfall: result.TotalPinfall,
                fieldAverage: result.FieldAverage,
                highFinish: result.HighFinish,
                averageFinish: result.AverageFinish,
                bowlerOfTheYearPoints: result.BowlerOfTheYearPoints,
                seniorOfTheYearPoints: result.SeniorOfTheYearPoints,
                superSeniorOfTheYearPoints: result.SuperSeniorOfTheYearPoints,
                womanOfTheYearPoints: result.WomanOfTheYearPoints,
                youthOfTheYearPoints: result.YouthOfTheYearPoints,
                tournamentWinnings: result.TournamentWinnings,
                cupEarnings: result.CupEarnings,
                credits: result.Credits),
            ct);
        await _dbContext.SaveChangesAsync(ct);
    }

    private static Task<CompareSeasonStatsResponse?> CompareAsync(SeasonStatsComparison comparison, params string[] names)
        => comparison.CompareAsync(2026, names, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "CompareAsync should report identical when the stored rows match the live sources")]
    public async Task CompareAsync_ShouldBeIdentical_WhenStoredRowsMatch()
    {
        // Arrange
        await StoreAsync();

        // Act
        var response = await CompareAsync(CreateComparison());

        // Assert
        var result = response.ShouldNotBeNull();
        result.Identical.ShouldBeTrue();
        result.StoredAsOf.ShouldNotBeNull();
        result.Live.ShouldBe("None");
    }

    [Fact(DisplayName = "CompareAsync should list each stored figure that differs from the live sources")]
    public async Task CompareAsync_ShouldListStoredDifferences_WhenStoredRowsDiffer()
    {
        // Arrange
        await StoreAsync(totalGames: 99);

        // Act
        var response = await CompareAsync(CreateComparison());

        // Assert
        var result = response.ShouldNotBeNull();
        result.Identical.ShouldBeFalse();
        var difference = result.StoredDifferences.ShouldHaveSingleItem();
        difference.ShouldBe(new StatDifference(_bowler.Id, "TotalGames", "99", "1"));
        result.DifferenceCountByFigure["TotalGames"].ShouldBe(1);
        result.SwitchDifferences.ShouldBeEmpty();
    }

    [Fact(DisplayName = "CompareAsync should list what switching a source would change, and save nothing")]
    public async Task CompareAsync_ShouldListSwitchDifferences_WithoutWriting()
    {
        // Arrange - the website's game is 220 where the Software's is 200.
        await StoreAsync();

        // Act
        var response = await CompareAsync(CreateComparison(), "Qualifying");

        // Assert
        var result = response.ShouldNotBeNull();
        result.Candidate.ShouldBe("Qualifying");
        result.StoredDifferences.ShouldBeEmpty();
        result.SwitchDifferences.Select(d => d.Figure).Order()
            .ShouldBe(["QualifyingHighGame", "TotalPinfall"]);
        (await _dbContext.BowlerSeasonStats.SingleAsync(TestContext.Current.CancellationToken)).TotalPinfall.ShouldBe(200);
    }

    [Theory(DisplayName = "CompareAsync should count a Placement Round problem only when that source is in play")]
    [InlineData(false, true, TestDisplayName = "Not switching it")]
    [InlineData(true, false, TestDisplayName = "Switching it")]
    public async Task CompareAsync_ShouldCountPlacementProblems_OnlyWhenSwitching(bool switching, bool identical)
    {
        // Arrange - the website holds no match play for the Placement Stage's tournament.
        var ct = TestContext.Current.CancellationToken;
        await StoreAsync();
        await _dbContext.Series.AddAsync(
            SeriesFactory.CreateFor(_season, [(_tournament, StageKind.Placement, null, null, null)]), ct);
        await _dbContext.SaveChangesAsync(ct);
        var comparison = CreateComparison(PlacementPlayFactory.Create());

        // Act
        var response = await CompareAsync(comparison, switching ? ["PlacementPlay"] : []);

        // Assert
        var result = response.ShouldNotBeNull();
        result.Identical.ShouldBe(identical);
        (switching ? result.Stops : result.PlacementDifferences).ShouldHaveSingleItem().ShouldContain("has not reached");
    }

    [Fact(DisplayName = "CompareAsync should stop the Placement Round switch when the website lacks a qualifying block")]
    public async Task CompareAsync_ShouldStop_WhenWebsiteLacksPlacementBlock()
    {
        // Arrange - finished match play on the website, and one more block in the Software.
        var ct = TestContext.Current.CancellationToken;
        await StoreAsync();
        var other = await AddFinalAsync();
        await _dbContext.SquadScores.AddAsync(
            SquadScoreFactory.Create(_tournament.Squads.Single().Id, other.Id, value: 180), ct);
        await _dbContext.Series.AddAsync(
            SeriesFactory.CreateFor(_season, [(_tournament, StageKind.Placement, null, null, null)]), ct);
        await _dbContext.SaveChangesAsync(ct);
        var comparison = CreateComparison(PlacementPlayFactory.Create(
            blocks: new Dictionary<BowlerId, QualifyingBlock> { [BowlerId.New()] = new(400, 210) }));

        // Act
        var response = await CompareAsync(comparison, "PlacementPlay");

        // Assert
        response.ShouldNotBeNull().Stops.ShouldContain(stop => stop.Contains("lacks squad scores"));
    }

    // A website final the stored bowler wins; the loser forfeits, so has no score.
    private async Task<Bowler> AddFinalAsync()
    {
        var other = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(other, TestContext.Current.CancellationToken);
        _dbContext.Attach(_tournament);
        _tournament.PutFinalist(MatchPlayDefinitionFactory.Finalist(_bowler.Id, 1)).IsError.ShouldBeFalse();
        _tournament.PutFinalist(MatchPlayDefinitionFactory.Finalist(other.Id, 2)).IsError.ShouldBeFalse();
        var winner = MatchPlayDefinitionFactory.Competitor(_bowler.Id, won: true, scores: [new(1, _bowler.Id, 200)]);
        var loser = MatchPlayDefinitionFactory.Competitor(other.Id, forfeited: true, scores: []);
        var match = _tournament.AddMatch(MatchPlayDefinitionFactory.Match(round: 2, competitors: [winner, loser]));
        match.IsError.ShouldBeFalse();
        _tournament.AddMatchCompetitor(match.Value, winner).IsError.ShouldBeFalse();
        _tournament.AddMatchCompetitor(match.Value, loser).IsError.ShouldBeFalse();
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return other;
    }

    private async Task<Neba.Api.Features.Series.Domain.Series> AddPlacementSeriesAsync()
    {
        var series = SeriesFactory.CreateFor(_season, [(_tournament, StageKind.Placement, null, null, null)]);
        await _dbContext.Series.AddAsync(series, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return series;
    }

    [Theory(DisplayName = "CompareAsync should list a Placement Round finish that differs, and read a Software forfeit as no score")]
    [InlineData(2, 0, TestDisplayName = "Same finishes, forfeit stored as 1")]
    [InlineData(4, 1, TestDisplayName = "Out in another round")]
    public async Task CompareAsync_ShouldListPlacementDifferences(int loserRound, int expected)
    {
        // Arrange - the other bowler needs a squad score for the website to be readable.
        var ct = TestContext.Current.CancellationToken;
        await StoreAsync();
        var other = await AddFinalAsync();
        await _dbContext.SquadScores.AddAsync(
            SquadScoreFactory.Create(_tournament.Squads.Single().Id, other.Id, value: 180), ct);
        await AddPlacementSeriesAsync();
        var comparison = CreateComparison(PlacementPlayFactory.Create(
            matchPlay: new Dictionary<BowlerId, MatchPlayFinish>
            {
                [_bowler.Id] = MatchPlayFinishFactory.Create(MatchPlayFinish.ChampionRound, 200),
                [other.Id] = MatchPlayFinishFactory.Create(loserRound, 1),
            }));

        // Act
        var response = await CompareAsync(comparison);

        // Assert
        var lines = response.ShouldNotBeNull().PlacementDifferences;
        lines.Count.ShouldBe(expected);
        lines.ShouldAllBe(line => line.Contains(other.Id.ToString()));
    }

    [Fact(DisplayName = "CompareAsync should report a Software Placement Round problem")]
    public async Task CompareAsync_ShouldReportSoftwarePlacementProblem()
    {
        // Arrange
        await StoreAsync();
        await AddPlacementSeriesAsync();
        var comparison = CreateComparison(PlacementPlayFactory.Create(problem: "Software could not be read."));

        // Act
        var response = await CompareAsync(comparison, "PlacementPlay");

        // Assert
        response.ShouldNotBeNull().Stops.ShouldContain(stop => stop.EndsWith("Software could not be read.", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "CompareAsync should set Cup earnings beside Series payouts, for bowlers on either side")]
    public async Task CompareAsync_ShouldListCupAgainstPayouts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var cups = new[] { CupResultRowFactory.Create(_bowler.Id, 100m, new DateOnly(2026, 6, 1)) };
        var paid = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(paid, ct);
        var series = await AddPlacementSeriesAsync();
        await _dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO app.series_payouts (series_id, position, bowler_id, amount)
            SELECT s.id, 1, {paid.Id.ToString()}, 300 FROM app.series s WHERE s.domain_id = {series.Id.ToString()}
            """,
            ct);
        var comparison = CreateComparison(PlacementPlayFactory.Create(), Software(cupResults: cups));

        // Act
        var response = await CompareAsync(comparison);

        // Assert
        response.ShouldNotBeNull().CupAgainstSeriesPayouts.ShouldBe(
            [new CupAgainstPayout(_bowler.Id, 100m, 0m), new CupAgainstPayout(paid.Id, 0m, 300m)], ignoreOrder: true);
    }

    [Fact(DisplayName = "CompareAsync should leave unlinked Software bowlers out of the differences and list them")]
    public async Task CompareAsync_ShouldListUnmappedBowlers()
    {
        // Arrange - the same score as the stored bowler, so the field average does not move.
        await StoreAsync();
        var ghost = BowlerId.New();
        var old = Software(
            otherQualifying: [QualifyingRowFactory.Create(ghost, _tournament.Id, score: 200, games: 1, highGame: 200)],
            unmappedBowlers: new Dictionary<BowlerId, int> { [ghost] = 555 },
            sideCutRows: 3);

        // Act
        var response = await CompareAsync(CreateComparison(old: old));

        // Assert
        var result = response.ShouldNotBeNull();
        result.StoredDifferences.ShouldBeEmpty();
        result.UnmappedSoftwareBowlerIds.ShouldBe([555]);
        result.SideCutRows.ShouldBe(3);
    }

    [Fact(DisplayName = "CompareAsync should return null when there is no season for the year")]
    public async Task CompareAsync_ShouldReturnNull_WhenNoSeason()
    {
        // Arrange
        var comparison = CreateComparison();

        // Act
        var response = await comparison.CompareAsync(2030, [], TestContext.Current.CancellationToken);

        // Assert
        response.ShouldBeNull();
    }

    [Theory(DisplayName = "POST stats compare should reject an old season or an unknown source")]
    [InlineData(2025, "Qualifying", TestDisplayName = "Before 2026")]
    [InlineData(2026, "Everything", TestDisplayName = "Unknown source")]
    [InlineData(2026, "4", TestDisplayName = "A number")]
    public async Task Compare_ShouldReturnBadRequest_WhenRequestIsInvalid(int seasonYear, string source)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var app = await StartAsync(ct);
        using var client = app.GetTestClient();

        // Act
        using var response = await client.PostAsJsonAsync(
            "/tournaments/stats/compare", new CompareSeasonStatsRequest(seasonYear, [source]), ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await app.StopAsync(ct);
    }

    [Fact(DisplayName = "POST stats compare should return the report, with bowler ids as text")]
    public async Task Compare_ShouldReturnReport()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var app = await StartAsync(ct);
        using var client = app.GetTestClient();

        // Act - nothing is stored, so the bowler is a difference.
        using var response = await client.PostAsJsonAsync(
            "/tournaments/stats/compare", new CompareSeasonStatsRequest(2026, null), ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        var difference = body.GetProperty("storedDifferences").EnumerateArray().Single();
        difference.GetProperty("bowlerId").GetString().ShouldBe(_bowler.Id.ToString());
        difference.GetProperty("figure").GetString().ShouldBe("Bowler");
        await app.StopAsync(ct);
    }

    // Stopped by each test, never disposed: see docs/learnings/testing.md.
    private async Task<WebApplication> StartAsync(CancellationToken ct)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var comparison = CreateComparison();
        builder.Services.AddSingleton(comparison);

        var app = builder.Build();
        app.MapCompareSeasonStats();
        await app.StartAsync(ct);

        return app;
    }
}