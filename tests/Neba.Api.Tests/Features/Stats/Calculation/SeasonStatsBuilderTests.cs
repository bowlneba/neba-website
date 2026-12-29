using Microsoft.Extensions.DependencyInjection;
using Microsoft.FeatureManagement;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Stats;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Stats;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Stats.Calculation;

[IntegrationTest]
[Component("Stats")]
public sealed class SeasonStatsBuilderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 3, 7);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season = SeasonFactory.Create(startDate: new(2026, 1, 1), endDate: new(2026, 12, 31));
    private int _nextLegacyId = 1;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.Seasons.AddAsync(_season);
        await _dbContext.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task<Bowler> AddBowlerAsync(bool linked = true, Gender? gender = null, DateOnly? dateOfBirth = null)
    {
        var bowler = BowlerFactory.Create(
            legacyId: linked ? _nextLegacyId++ : null, gender: gender, dateOfBirth: dateOfBirth);
        await _dbContext.Bowlers.AddAsync(bowler, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    // A finished tournament with one squad, a result for each placed bowler and their qualifying games.
    private async Task<Tournament> AddTournamentAsync(
        IReadOnlyList<Bowler> placed,
        TournamentType? type = null,
        bool linked = true,
        bool finished = true,
        IReadOnlyList<int>? games = null,
        Action<Tournament>? arrange = null)
    {
        var ct = TestContext.Current.CancellationToken;
        var tournament = TournamentFactory.Create(
            tournamentType: type, startDate: Day, endDate: Day, seasonId: _season.Id,
            legacyId: linked ? _nextLegacyId++ : null);
        tournament.AddSquad(new DateTimeOffset(Day, new TimeOnly(15, 0), TimeSpan.Zero)).IsError.ShouldBeFalse();

        if (finished)
        {
            tournament.CompleteTournament(entryCount: 100).IsError.ShouldBeFalse();
            for (var i = 0; i < placed.Count; i++)
            {
                tournament.AddResult(placed[i].Id, place: i + 1, prizeMoney: 100m, points: 50).IsError.ShouldBeFalse();
            }
        }

        arrange?.Invoke(tournament);
        await _dbContext.Tournaments.AddAsync(tournament, ct);

        var squadId = tournament.Squads.Single().Id;
        foreach (var bowler in placed)
        {
            var scores = games ?? [200, 210];
            for (var game = 0; game < scores.Count; game++)
            {
                await _dbContext.SquadScores.AddAsync(
                    SquadScoreFactory.Create(squadId, bowler.Id, (short)(game + 1), scores[game]), ct);
            }
        }

        await _dbContext.SaveChangesAsync(ct);

        return tournament;
    }

    // The winner takes two games, 220 and 230; the loser 180 and 190.
    private static Action<Tournament> Final(Bowler winner, Bowler loser) => tournament =>
    {
        var winning = MatchPlayDefinitionFactory.Competitor(
            winner.Id, won: true, scores: [new(1, winner.Id, 220), new(2, winner.Id, 230)]);
        var losing = MatchPlayDefinitionFactory.Competitor(
            loser.Id, scores: [new(1, loser.Id, 180), new(2, loser.Id, 190)]);

        tournament.PutFinalist(MatchPlayDefinitionFactory.Finalist(winner.Id, 1)).IsError.ShouldBeFalse();
        tournament.PutFinalist(MatchPlayDefinitionFactory.Finalist(loser.Id, 2)).IsError.ShouldBeFalse();
        var match = tournament.AddMatch(MatchPlayDefinitionFactory.Match(competitors: [winning, losing]));
        match.IsError.ShouldBeFalse();
        tournament.AddMatchCompetitor(match.Value, winning).IsError.ShouldBeFalse();
        tournament.AddMatchCompetitor(match.Value, losing).IsError.ShouldBeFalse();
    };

    private static SeasonTournament Listed(Tournament tournament)
        => SeasonTournamentFactory.Create(tournament.Id, Day, Day, type: TournamentType.Singles);

    private static SoftwareStats Software(
        IReadOnlyCollection<Bowler> linked,
        IReadOnlyCollection<SeasonTournament>? tournaments = null,
        IReadOnlyCollection<QualifyingRow>? qualifying = null,
        IReadOnlyCollection<SoftwareMatchPlayRow>? matchPlay = null,
        IReadOnlyDictionary<(BowlerId, TournamentId), int?>? sideCuts = null)
        => SoftwareStatsFactory.Create(
            tournaments, qualifying, matchPlay, sideCuts,
            linkedBowlers: linked.Where(b => b.LegacyId is not null).Select(b => b.Id).ToHashSet());

    private async Task<SeasonStatsBuild> BuildAsync(SoftwareStats old, StatsSources website)
    {
        var software = new Mock<ISoftwareStatsSource>(MockBehavior.Strict);
        software
            .Setup(s => s.ReadAsync(It.IsAny<Season>(), It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(old);
        _dbContext.ChangeTracker.Clear();

        return await new SeasonStatsBuilder(_dbContext, software.Object)
            .BuildAsync(_season, website, TestContext.Current.CancellationToken);
    }

    private static SeasonStatsResult For(SeasonStatsBuild build, Bowler bowler)
        => build.Results.Single(r => r.BowlerId == bowler.Id);

    [Fact(DisplayName = "BuildAsync should use the Software rows and leave out an unlinked bowler when no source is on")]
    public async Task BuildAsync_ShouldUseSoftwareRows_WhenNoSourceIsOn()
    {
        // Arrange
        var linked = await AddBowlerAsync();
        var unlinked = await AddBowlerAsync(linked: false);
        var tournament = await AddTournamentAsync([linked, unlinked]);
        var old = Software(
            [linked], [Listed(tournament)],
            [QualifyingRowFactory.Create(linked.Id, tournament.Id, score: 999, games: 5)]);

        // Act
        var build = await BuildAsync(old, StatsSources.None);

        // Assert
        build.Results.ShouldHaveSingleItem().BowlerId.ShouldBe(linked.Id);
        For(build, linked).TotalPinfall.ShouldBe(999);
        build.Stops.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildAsync should read tournaments from the website, linked or not, when that source is on")]
    public async Task BuildAsync_ShouldReadWebsiteTournaments_WhenTournamentsIsOn()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        await AddTournamentAsync([bowler], linked: false);

        // Act
        var build = await BuildAsync(Software([bowler]), StatsSources.Tournaments);

        // Assert
        For(build, bowler).EligibleTournaments.ShouldBe(1);
        For(build, bowler).TournamentWinnings.ShouldBe(100m);
    }

    [Fact(DisplayName = "BuildAsync should count an unlinked bowler and read age and gender from the website when bowlers is on")]
    public async Task BuildAsync_ShouldReadWebsiteBowlers_WhenBowlersIsOn()
    {
        // Arrange
        var bowler = await AddBowlerAsync(linked: false, gender: Gender.Female, dateOfBirth: new DateOnly(1960, 1, 1));
        await AddTournamentAsync([bowler]);

        // Act
        var build = await BuildAsync(Software([]), StatsSources.Bowlers);

        // Assert
        For(build, bowler).IsWoman.ShouldBeTrue();
        For(build, bowler).IsSuperSenior.ShouldBeTrue();
    }

    [Fact(DisplayName = "BuildAsync should work out qualifying figures from squad scores when qualifying is on")]
    public async Task BuildAsync_ShouldReadSquadScores_WhenQualifyingIsOn()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([bowler], games: [200, 210, 220, 230, 240]);

        // Act
        var build = await BuildAsync(Software([bowler], [Listed(tournament)]), StatsSources.Qualifying);

        // Assert
        var row = For(build, bowler);
        row.TotalEntries.ShouldBe(1);
        row.TotalGames.ShouldBe(5);
        row.TotalPinfall.ShouldBe(1100);
        row.HighBlock.ShouldBe(1100);
        row.QualifyingHighGame.ShouldBe(240);
        build.Stops.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildAsync should stop when a bowler has a result and no squad score")]
    public async Task BuildAsync_ShouldStop_WhenResultHasNoSquadScore()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([bowler], games: []);

        // Act
        var build = await BuildAsync(Software([bowler], [Listed(tournament)]), StatsSources.Qualifying);

        // Assert
        build.Stops.ShouldHaveSingleItem().ShouldContain("no squad score");
    }

    [Fact(DisplayName = "BuildAsync should stop when the website has fewer qualifying games than the Software")]
    public async Task BuildAsync_ShouldStop_WhenWebsiteHasFewerQualifyingGames()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([bowler]);
        var old = Software(
            [bowler], [Listed(tournament)], [QualifyingRowFactory.Create(bowler.Id, tournament.Id, games: 5)]);

        // Act
        var build = await BuildAsync(old, StatsSources.Qualifying);

        // Assert
        build.Stops.ShouldHaveSingleItem().ShouldContain("fewer qualifying games");
    }

    [Fact(DisplayName = "BuildAsync should keep the Software qualifying rows of a Baker tournament")]
    public async Task BuildAsync_ShouldKeepSoftwareQualifying_ForBakerTournament()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([bowler], type: TournamentType.Baker, games: []);
        var old = Software(
            [bowler], [Listed(tournament)], [QualifyingRowFactory.Create(bowler.Id, tournament.Id, score: 999)]);

        // Act
        var build = await BuildAsync(old, StatsSources.Qualifying);

        // Assert
        For(build, bowler).TotalPinfall.ShouldBe(999);
        build.Stops.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildAsync should keep the Software rows of a listed tournament the website does not hold")]
    public async Task BuildAsync_ShouldKeepSoftwareRows_ForTournamentWithNoWebsiteRecord()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var missing = SeasonTournamentFactory.Create(startDate: Day, endDate: Day);
        var old = Software(
            [bowler], [missing],
            [QualifyingRowFactory.Create(bowler.Id, missing.Id, score: 999)],
            [SoftwareMatchPlayRowFactory.Create(MatchPlayRowFactory.Create(bowler.Id, missing.Id, score: 201), false)]);

        // Act
        var build = await BuildAsync(old, StatsSources.Qualifying | StatsSources.MatchPlay);

        // Assert
        For(build, bowler).TotalPinfall.ShouldBe(1200);
        build.Stops.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildAsync should read singles match play from the website when match play is on")]
    public async Task BuildAsync_ShouldReadMatches_WhenMatchPlayIsOn()
    {
        // Arrange
        var winner = await AddBowlerAsync();
        var loser = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([winner, loser], arrange: Final(winner, loser));

        // Act
        var build = await BuildAsync(Software([winner, loser], [Listed(tournament)]), StatsSources.MatchPlay);

        // Assert
        var row = For(build, winner);
        row.MatchPlayWins.ShouldBe(1);
        row.MatchPlayGames.ShouldBe(2);
        row.MatchPlayPinfall.ShouldBe(450);
        row.MatchPlayHighGame.ShouldBe(230);
        For(build, loser).MatchPlayLosses.ShouldBe(1);
        build.Stops.ShouldBeEmpty();
    }

    [Theory(DisplayName = "BuildAsync should not count a Software row with no game as missing match play")]
    [InlineData(1, TestDisplayName = "Forfeit")]
    [InlineData(0, TestDisplayName = "Unscored")]
    public async Task BuildAsync_ShouldNotStop_WhenSoftwareRowHasNoGame(int score)
    {
        // Arrange
        var winner = await AddBowlerAsync();
        var loser = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([winner, loser], arrange: Final(winner, loser));
        var extra = SoftwareMatchPlayRowFactory.Create(MatchPlayRowFactory.Create(loser.Id, tournament.Id, score, games: 3), false);

        // Act
        var build = await BuildAsync(
            Software([winner, loser], [Listed(tournament)], matchPlay: [extra]), StatsSources.MatchPlay);

        // Assert
        build.Stops.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildAsync should stop when the website has fewer match play games than the Software")]
    public async Task BuildAsync_ShouldStop_WhenWebsiteHasFewerMatchPlayGames()
    {
        // Arrange
        var winner = await AddBowlerAsync();
        var loser = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([winner, loser], arrange: Final(winner, loser));
        var old = SoftwareMatchPlayRowFactory.Create(MatchPlayRowFactory.Create(winner.Id, tournament.Id, score: 600, games: 3), false);

        // Act
        var build = await BuildAsync(
            Software([winner, loser], [Listed(tournament)], matchPlay: [old]), StatsSources.MatchPlay);

        // Assert
        build.Stops.ShouldHaveSingleItem().ShouldContain("fewer match play games");
    }

    [Fact(DisplayName = "BuildAsync should stop when a finished singles tournament's match play has not reached the website")]
    public async Task BuildAsync_ShouldStop_WhenMatchPlayIsMissing()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([bowler]);
        var old = SoftwareMatchPlayRowFactory.Create(MatchPlayRowFactory.Create(bowler.Id, tournament.Id), false);

        // Act
        var build = await BuildAsync(
            Software([bowler], [Listed(tournament)], matchPlay: [old]), StatsSources.MatchPlay);

        // Assert
        build.Stops.ShouldHaveSingleItem().ShouldContain("match play has not reached the website");
    }

    [Theory(DisplayName = "BuildAsync should keep the Software match play where the website has nothing to read")]
    [InlineData(true, false, true, TestDisplayName = "Team tournament")]
    [InlineData(false, true, true, TestDisplayName = "Round robin only")]
    [InlineData(false, false, false, TestDisplayName = "Tournament not finished")]
    public async Task BuildAsync_ShouldKeepSoftwareMatchPlay_WhenWebsiteRecordsNone(
        bool isTeam, bool isRoundRobin, bool finished)
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync(
            [bowler], type: isTeam ? TournamentType.Doubles : TournamentType.Singles, finished: finished);
        var old = SoftwareMatchPlayRowFactory.Create(MatchPlayRowFactory.Create(bowler.Id, tournament.Id, score: 215), isRoundRobin);

        // Act
        var build = await BuildAsync(
            Software([bowler], [Listed(tournament)], matchPlay: [old]), StatsSources.MatchPlay);

        // Assert
        For(build, bowler).MatchPlayPinfall.ShouldBe(215);
        build.Stops.ShouldBeEmpty();
    }

    [Theory(DisplayName = "BuildAsync should ignore side cuts only when that source is on")]
    [InlineData(false, 5, TestDisplayName = "Side cut bonus")]
    [InlineData(true, 50, TestDisplayName = "Full points")]
    public async Task BuildAsync_ShouldIgnoreSideCuts_WhenNoSideCutsIsOn(bool isOn, int expectedPoints)
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([bowler]);
        var old = Software(
            [bowler], [Listed(tournament)],
            sideCuts: new Dictionary<(BowlerId, TournamentId), int?> { [(bowler.Id, tournament.Id)] = 1 });

        // Act
        var build = await BuildAsync(old, isOn ? StatsSources.NoSideCuts : StatsSources.None);

        // Assert
        For(build, bowler).BowlerOfTheYearPoints.ShouldBe(expectedPoints);
    }

    [Fact(DisplayName = "BuildAsync should leave out a website tournament the Software is not linked to while tournaments is off")]
    public async Task BuildAsync_ShouldLeaveOutUnlinkedTournament_WhenTournamentsIsOff()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        await AddTournamentAsync([bowler], linked: false);

        // Act
        var build = await BuildAsync(Software([bowler]), StatsSources.None);

        // Assert
        build.Results.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildAsync should drop an unlinked bowler's website scores and matches, with no stop, while bowlers is off")]
    public async Task BuildAsync_ShouldDropUnlinkedBowler_WhenBowlersIsOff()
    {
        // Arrange
        var linked = await AddBowlerAsync();
        var unlinked = await AddBowlerAsync(linked: false);
        var tournament = await AddTournamentAsync([linked, unlinked], arrange: Final(linked, unlinked));

        // Act
        var build = await BuildAsync(
            Software([linked], [Listed(tournament)]), StatsSources.Qualifying | StatsSources.MatchPlay);

        // Assert
        build.Results.ShouldHaveSingleItem().BowlerId.ShouldBe(linked.Id);
        build.Stops.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildAsync should keep all the Software match play of a tournament with any round robin row")]
    public async Task BuildAsync_ShouldKeepSoftwareMatchPlay_WhenRoundRobinAndFinalsAreMixed()
    {
        // Arrange
        var winner = await AddBowlerAsync();
        var loser = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([winner, loser], arrange: Final(winner, loser));
        SoftwareMatchPlayRow[] old =
        [
            SoftwareMatchPlayRowFactory.Create(MatchPlayRowFactory.Create(winner.Id, tournament.Id, score: 900, games: 5), true),
            SoftwareMatchPlayRowFactory.Create(MatchPlayRowFactory.Create(winner.Id, tournament.Id, score: 215)),
        ];

        // Act
        var build = await BuildAsync(
            Software([winner, loser], [Listed(tournament)], matchPlay: old), StatsSources.MatchPlay);

        // Assert
        For(build, winner).MatchPlayPinfall.ShouldBe(1115);
        build.Stops.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildAsync should ask the Software about every website participant, with or without a result")]
    public async Task BuildAsync_ShouldPassEveryParticipant_ToTheSoftwareRead()
    {
        // Arrange - one bowler has a result, one only a squad score, two only a match.
        var placed = await AddBowlerAsync();
        var scoredOnly = await AddBowlerAsync();
        var winner = await AddBowlerAsync();
        var loser = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([placed], arrange: Final(winner, loser));
        await _dbContext.SquadScores.AddAsync(
            SquadScoreFactory.Create(tournament.Squads.Single().Id, scoredOnly.Id), TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _dbContext.ChangeTracker.Clear();

        IReadOnlyCollection<BowlerId> asked = [];
        var software = new Mock<ISoftwareStatsSource>(MockBehavior.Strict);
        software
            .Setup(s => s.ReadAsync(It.IsAny<Season>(), It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
            .Callback<Season, IReadOnlyCollection<BowlerId>, CancellationToken>((_, ids, _) => asked = ids)
            .ReturnsAsync(SoftwareStatsFactory.Create());

        // Act
        await new SeasonStatsBuilder(_dbContext, software.Object)
            .BuildAsync(_season, StatsSources.None, TestContext.Current.CancellationToken);

        // Assert
        asked.ShouldBe([placed.Id, scoredOnly.Id, winner.Id, loser.Id], ignoreOrder: true);
    }

    [Fact(DisplayName = "AddStats should register the season stats builder and regenerator")]
    public void AddStats_ShouldRegisterBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddScoped(_ => _dbContext);
        services.AddScoped(_ => new Mock<ISoftwareStatsSource>(MockBehavior.Strict).Object);
        services.AddScoped(_ => new Mock<IFeatureManager>(MockBehavior.Strict).Object);
        services.AddScoped(_ => new Mock<IKeyedLockProvider>(MockBehavior.Strict).Object);
        services.AddSingleton(new Mock<IFusionCache>(MockBehavior.Strict).Object); // an instance, so it is not disposed
        services.AddScoped(_ => new Mock<IDomainEventPublisher>(MockBehavior.Strict).Object);
        services.AddScoped(_ => new Mock<IManualInterventionNotifier>(MockBehavior.Strict).Object);
        services.AddLogging();

        // Act
        services.AddStats();

        // Assert
        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<SeasonStatsBuilder>().ShouldNotBeNull();
        scope.ServiceProvider.GetRequiredService<SeasonStatsRegenerator>().ShouldNotBeNull();
    }
}