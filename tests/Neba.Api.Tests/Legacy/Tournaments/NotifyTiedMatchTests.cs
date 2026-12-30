using System.Globalization;
using System.Text.RegularExpressions;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using Match = System.Text.RegularExpressions.Match;

namespace Neba.Api.Tests.Legacy.Tournaments;

[IntegrationTest]
[Component("Legacy")]
public sealed partial class NotifyTiedMatchJobTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const int LegacyTournamentId = 500;

    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly List<DiscordAlert> _alerts = [];
    private AppDbContext _dbContext = null!;

    public async ValueTask InitializeAsync()
    {
        _dbContext = fixture.CreateDbContext();
        await fixture.ResetAsync();

        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    [Fact(DisplayName = "A tie that lacks scores is posted with both bowlers' ids")]
    public async Task NotifyAsync_ShouldPost_WhenTieLacksScores()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tie, bowlers, tournament) = await SeedAsync(null, ct);

        // Act
        await CreateJob().NotifyAsync(LegacyTournamentId, tie, ct);

        // Assert
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        alert.Title.ShouldBe("Match play tie: enter the tie breaker scores");
        alert.Body.ShouldContain($"website {bowlers[0].Id}, Software 1, advanced");
        alert.Body.ShouldContain($"website {bowlers[1].Id}, Software 2, did not advance");
        alert.Body.ShouldNotContain(bowlers[2].Id.ToString());
        alert.Body.ShouldContain("Expect 2 rows updated.");
        alert.Body.ShouldEndWith("```\nAfter you run it, if the tournament is completed, open Reports in its portal and choose Remake for the bracket.");
        alert.Metadata.ShouldNotBeNull().ShouldBe(
            new Dictionary<string, string>
            {
                ["Tournament"] = string.Create(CultureInfo.InvariantCulture, $"{tournament.Name}, {tournament.EndDate:MMMM d, yyyy}"),
                ["Round"] = "Round of 2",
                ["Match"] = "1",
                ["Tied score"] = "210",
            },
            ignoreOrder: true);
    }

    [Theory(DisplayName = "Nothing is posted once the tie is scored or gone")]
    [InlineData(true, TestDisplayName = "Scored")]
    [InlineData(false, TestDisplayName = "Untied")]
    public async Task NotifyAsync_ShouldPostNothing_WhenTieIsSettled(bool scored)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tie, _, _) = await SeedAsync(null, ct);
        await _dbContext.Database.ExecuteSqlRawAsync(
            scored
                ? "UPDATE app.match_competitors SET tie_breaker_score = 30"
                : "UPDATE app.match_game_scores SET score = 190 WHERE match_competitor_id IN (SELECT id FROM app.match_competitors WHERE NOT won)",
            ct);

        // Act
        await CreateJob().NotifyAsync(LegacyTournamentId, tie, ct);

        // Assert
        _alerts.ShouldBeEmpty();
    }

    [Theory(DisplayName = "The posted SQL, filled in by comment line, scores only the tied bowlers of its match")]
    [InlineData(false, TestDisplayName = "Single elimination")]
    [InlineData(true, TestDisplayName = "Bracket side")]
    public async Task NotifyAsync_ShouldPostSqlThatStoresScores(bool hasSide)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tie, bowlers, _) = await SeedAsync(hasSide ? MatchBracketSide.Losers : null, ct);
        await CreateJob().NotifyAsync(LegacyTournamentId, tie, ct);
        var body = _alerts.Single().Body;
        var sql = SqlBlock().Match(body).Groups[1].Value;
        var expected = new Dictionary<string, int> { [bowlers[0].Id.ToString()] = 30, [bowlers[1].Id.ToString()] = 25 };
        foreach (Match comment in CommentLine().Matches(body))
        {
            sql = sql.Replace(
                $"<SCORE_{comment.Groups[1].Value}>",
                expected[comment.Groups[2].Value].ToString(CultureInfo.InvariantCulture),
                StringComparison.Ordinal);
        }

        // Act
        var updated = await _dbContext.Database.ExecuteSqlRawAsync(sql, ct);

        // Assert
        updated.ShouldBe(2);
        var tournament = await _dbContext.Tournaments.AsNoTracking()
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors)
            .AsSplitQuery()
            .SingleAsync(t => t.LegacyId == LegacyTournamentId, ct);
        var finalists = tournament.Finalists.ToDictionary(f => f.Id, f => f.BowlerId.ToString());
        var scored = tournament.Matches
            .SelectMany(m => m.Competitors.Where(c => c.TieBreakerScore is not null)
                .Select(c => (m.BracketSide?.Value, m.Round, m.MatchNumber, Bowler: finalists[c.TournamentFinalistId], c.TieBreakerScore)))
            .ToList();
        scored.ShouldBe(
            [.. expected.Select(e => (tie.BracketSide, tie.Round, (short)1, e.Key, (int?)e.Value))],
            ignoreOrder: true);
    }

    [Fact(DisplayName = "A notice that cannot get the lock throws, so Hangfire retries")]
    public async Task NotifyAsync_ShouldThrow_WhenLockIsHeld()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(p => p.TryAcquireAsync("match-play:500", TimeSpan.FromMinutes(1), ct))
            .ReturnsAsync((IDisposable?)null);
        var job = new NotifyTiedMatchJob(_dbContext, locks.Object, _notifier.Object);
        var tie = new TiedMatch(null, MatchPlayDefinitionFactory.ValidRound, []);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() => job.NotifyAsync(LegacyTournamentId, tie, ct));
    }

    [GeneratedRegex("```sql\n(.*)\n```", RegexOptions.Singleline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SqlBlock();

    [GeneratedRegex(@"^-- (\d+): .*, website (\S+),", RegexOptions.Multiline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex CommentLine();

    private NotifyTiedMatchJob CreateJob()
    {
        var handle = new Mock<IDisposable>(MockBehavior.Strict);
        handle.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(p => p.TryAcquireAsync("match-play:500", TimeSpan.FromMinutes(1), It.IsAny<CancellationToken>()))
            .ReturnsAsync(handle.Object);

        return new NotifyTiedMatchJob(_dbContext, locks.Object, _notifier.Object);
    }

    // Two bowlers tie a final on the factory's default score and a third trails them. The same two also
    // meet under another match number, round and side, which the notice's SQL must leave alone.
    private async Task<(TiedMatch Tie, Neba.Api.Features.Bowlers.Domain.Bowler[] Bowlers, Tournament Tournament)> SeedAsync(
        MatchBracketSide? side, CancellationToken ct)
    {
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(legacyId: LegacyTournamentId, seasonId: season.Id);
        var bowlers = new[]
        {
            BowlerFactory.Create(legacyId: 1),
            // A line break in a name must not end the SQL comment it sits in.
            BowlerFactory.Create(name: NameFactory.Create(lastName: "Doe\nSmith"), legacyId: 2),
            BowlerFactory.Create(legacyId: 3),
        };
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.Bowlers.AddRangeAsync(bowlers, ct);
        await _dbContext.Tournaments.AddAsync(tournament, ct);

        foreach (var bowler in bowlers)
        {
            tournament.PutFinalist(MatchPlayDefinitionFactory.Finalist(bowler.Id)).IsError.ShouldBeFalse();
        }

        MatchCompetitorDefinition[] pair =
        [
            MatchPlayDefinitionFactory.Competitor(bowlers[0].Id, won: true),
            MatchPlayDefinitionFactory.Competitor(bowlers[1].Id),
        ];
        var trailing = MatchPlayDefinitionFactory.Competitor(
            bowlers[2].Id, scores: [new(1, bowlers[2].Id, MatchPlayDefinitionFactory.ValidLosingScore)]);
        AddMatch(tournament, MatchPlayDefinitionFactory.Match(side: side), [.. pair, trailing]);
        AddMatch(tournament, MatchPlayDefinitionFactory.Match(side: side, matchNumber: 2), pair);
        AddMatch(tournament, MatchPlayDefinitionFactory.Match(side: side, round: 4), pair);
        AddMatch(tournament, MatchPlayDefinitionFactory.Match(side: side is null ? MatchBracketSide.Losers : MatchBracketSide.Winners), pair);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return (new TiedMatch(side?.Value, MatchPlayDefinitionFactory.ValidRound, [bowlers[0].Id, bowlers[1].Id]), bowlers, tournament);
    }

    private static void AddMatch(Tournament tournament, MatchDefinition match, IReadOnlyList<MatchCompetitorDefinition> competitors)
    {
        var matchId = tournament.AddMatch(match).Value;
        foreach (var competitor in competitors)
        {
            tournament.AddMatchCompetitor(matchId, competitor).IsError.ShouldBeFalse();
        }
    }
}