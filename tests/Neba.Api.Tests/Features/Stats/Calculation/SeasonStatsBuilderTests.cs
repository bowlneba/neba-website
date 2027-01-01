using Microsoft.Extensions.DependencyInjection;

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
            tournamentType: type, startDate: Day, endDate: Day,
            legacyId: linked ? _nextLegacyId++ : null, seasonId: _season.Id);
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

    private static SoftwareStats Software(
        IReadOnlyCollection<QualifyingRow>? qualifying = null,
        IReadOnlyCollection<SoftwareMatchPlayRow>? matchPlay = null)
        => SoftwareStatsFactory.Create(qualifying, matchPlay);

    private Task<SeasonStatsBuild> BuildAsync(SoftwareStats old)
    {
        var software = new Mock<ISoftwareStatsSource>(MockBehavior.Strict);
        software
            .Setup(s => s.ReadAsync(It.IsAny<Season>(), It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(old);
        _dbContext.ChangeTracker.Clear();

        return new SeasonStatsBuilder(_dbContext, software.Object)
            .BuildAsync(_season, TestContext.Current.CancellationToken);
    }

    private static SeasonStatsResult For(SeasonStatsBuild build, Bowler bowler)
        => build.Results.Single(r => r.BowlerId == bowler.Id);

    [Fact(DisplayName = "BuildAsync should count side cash in winnings, scholarship included")]
    public async Task BuildAsync_ShouldCountSideCash()
    {
        // Arrange
        var bowler = await AddBowlerAsync(dateOfBirth: new DateOnly(2012, 1, 1));
        var tournament = await AddTournamentAsync([bowler]);
        var list = TournamentPrizeListFactory.Create(tournament.Id);
        list.ReplaceSidePrizes(
            [SidePrizeDefinitionFactory.HighSideCut(bowler.Id, isScholarship: true)],
            50m,
            SidePrizeFactsFactory.Create(
                bowlerIds: new HashSet<BowlerId> { bowler.Id },
                datesOfBirth: new Dictionary<BowlerId, DateOnly?> { [bowler.Id] = bowler.DateOfBirth }),
            TournamentPrizeListFactory.ValidSavedAtUtc).IsError.ShouldBeFalse();
        await _dbContext.AddAsync(list, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var build = await BuildAsync(Software());

        // Assert
        For(build, bowler).TournamentWinnings.ShouldBe(150m);
    }

    [Fact(DisplayName = "BuildAsync should count side fund money in winnings, scholarship included")]
    public async Task BuildAsync_ShouldCountSideFundMoney()
    {
        // Arrange
        var bowler = await AddBowlerAsync(dateOfBirth: new DateOnly(2012, 1, 1));
        var tournament = await AddTournamentAsync([bowler]);
        var fund = SidePrizeFundFactory.Create(tournament.Id);
        fund.ReplaceWinners(
            [SidePrizeFundWinnerDefinitionFactory.Create(bowler.Id, isScholarship: true)],
            SidePrizeFundFactsFactory.Create(
                bowlers: new Dictionary<BowlerId, SidePrizeFundBowler> { [bowler.Id] = SidePrizeFundBowlerFactory.Create() }))
            .IsError.ShouldBeFalse();
        await _dbContext.AddAsync(fund, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var build = await BuildAsync(Software());

        // Assert
        For(build, bowler).TournamentWinnings.ShouldBe(200m);
    }

    [Fact(DisplayName = "BuildAsync should read tournaments from the website, linked to the Software or not")]
    public async Task BuildAsync_ShouldReadWebsiteTournaments_LinkedOrNot()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        await AddTournamentAsync([bowler], linked: false);

        // Act
        var build = await BuildAsync(Software());

        // Assert
        For(build, bowler).EligibleTournaments.ShouldBe(1);
        For(build, bowler).TournamentWinnings.ShouldBe(100m);
    }

    [Fact(DisplayName = "BuildAsync should count an unlinked bowler and read age and gender from the website")]
    public async Task BuildAsync_ShouldReadWebsiteBowlers_LinkedOrNot()
    {
        // Arrange
        var bowler = await AddBowlerAsync(linked: false, gender: Gender.Female, dateOfBirth: new DateOnly(1960, 1, 1));
        await AddTournamentAsync([bowler]);

        // Act
        var build = await BuildAsync(Software());

        // Assert
        For(build, bowler).IsWoman.ShouldBeTrue();
        For(build, bowler).IsSuperSenior.ShouldBeTrue();
    }

    [Fact(DisplayName = "BuildAsync should work out qualifying figures from squad scores")]
    public async Task BuildAsync_ShouldReadSquadScores_ForQualifying()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        await AddTournamentAsync([bowler], games: [200, 210, 220, 230, 240]);

        // Act
        var build = await BuildAsync(Software());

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
        await AddTournamentAsync([bowler], games: []);

        // Act
        var build = await BuildAsync(Software());

        // Assert
        build.Stops.ShouldHaveSingleItem().ShouldContain("no squad score");
    }

    [Fact(DisplayName = "BuildAsync should stop when the website has fewer qualifying games than the Software")]
    public async Task BuildAsync_ShouldStop_WhenWebsiteHasFewerQualifyingGames()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([bowler]);
        var old = Software([QualifyingRowFactory.Create(bowler.Id, tournament.Id, games: 5)]);

        // Act
        var build = await BuildAsync(old);

        // Assert
        build.Stops.ShouldHaveSingleItem().ShouldContain("fewer qualifying games");
    }

    [Fact(DisplayName = "BuildAsync should keep the Software qualifying rows of a Baker tournament")]
    public async Task BuildAsync_ShouldKeepSoftwareQualifying_ForBakerTournament()
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync([bowler], type: TournamentType.Baker, games: []);
        var old = Software([QualifyingRowFactory.Create(bowler.Id, tournament.Id, score: 999)]);

        // Act
        var build = await BuildAsync(old);

        // Assert
        For(build, bowler).TotalPinfall.ShouldBe(999);
        build.Stops.ShouldBeEmpty();
    }

    [Fact(DisplayName = "BuildAsync should read singles match play from the website")]
    public async Task BuildAsync_ShouldReadMatches_ForSinglesMatchPlay()
    {
        // Arrange
        var winner = await AddBowlerAsync();
        var loser = await AddBowlerAsync();
        await AddTournamentAsync([winner, loser], arrange: Final(winner, loser));

        // Act
        var build = await BuildAsync(Software());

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
            Software(matchPlay: [extra]));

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
            Software(matchPlay: [old]));

        // Assert
        build.Stops.ShouldHaveSingleItem().ShouldContain("fewer match play games");
    }

    [Theory(DisplayName = "BuildAsync should leave out a tournament that was not completed")]
    [InlineData(false, false, TestDisplayName = "Still open")]
    [InlineData(false, true, TestDisplayName = "Still open, Baker")]
    [InlineData(true, false, TestDisplayName = "Cancelled")]
    public async Task BuildAsync_ShouldLeaveOut_TournamentNotCompleted(bool isCancelled, bool isBaker)
    {
        // Arrange - a completed tournament, then one that has scores on the website and rows in the Software.
        var bowler = await AddBowlerAsync();
        await AddTournamentAsync([bowler]);
        var other = await AddTournamentAsync(
            [bowler], type: isBaker ? TournamentType.Baker : TournamentType.Singles, finished: false,
            arrange: isCancelled ? t => t.CancelTournament().IsError.ShouldBeFalse() : null);
        var old = Software(
            [QualifyingRowFactory.Create(bowler.Id, other.Id, score: 999)],
            [SoftwareMatchPlayRowFactory.Create(MatchPlayRowFactory.Create(bowler.Id, other.Id, score: 600, games: 3), false)]);

        // Act
        var build = await BuildAsync(old);

        // Assert
        var row = For(build, bowler);
        row.TotalTournaments.ShouldBe(1);
        row.TotalGames.ShouldBe(2);
        row.TotalPinfall.ShouldBe(410);
        row.MatchPlayGames.ShouldBe(0);
        build.Stops.ShouldBeEmpty();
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
            Software(matchPlay: [old]));

        // Assert
        build.Stops.ShouldHaveSingleItem().ShouldContain("match play has not reached the website");
    }

    [Theory(DisplayName = "BuildAsync should keep the Software match play where the website has nothing to read")]
    [InlineData(true, false, TestDisplayName = "Team tournament")]
    [InlineData(false, true, TestDisplayName = "Round robin only")]
    public async Task BuildAsync_ShouldKeepSoftwareMatchPlay_WhenWebsiteRecordsNone(bool isTeam, bool isRoundRobin)
    {
        // Arrange
        var bowler = await AddBowlerAsync();
        var tournament = await AddTournamentAsync(
            [bowler], type: isTeam ? TournamentType.Doubles : TournamentType.Singles);
        var old = SoftwareMatchPlayRowFactory.Create(MatchPlayRowFactory.Create(bowler.Id, tournament.Id, score: 215), isRoundRobin);

        // Act
        var build = await BuildAsync(
            Software(matchPlay: [old]));

        // Assert
        For(build, bowler).MatchPlayPinfall.ShouldBe(215);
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
            Software(matchPlay: old));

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
            .BuildAsync(_season, TestContext.Current.CancellationToken);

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