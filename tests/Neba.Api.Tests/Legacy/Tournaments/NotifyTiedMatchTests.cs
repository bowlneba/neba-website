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
        var (tie, bowlers) = await SeedAsync(null, ct);

        // Act
        await CreateJob().NotifyAsync(LegacyTournamentId, tie, ct);

        // Assert
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        foreach (var bowler in bowlers)
        {
            alert.Body.ShouldContain($"website {bowler.Id}, Software {bowler.LegacyId?.ToString(CultureInfo.InvariantCulture)}");
        }

        alert.Metadata.ShouldNotBeNull()["Tied score"].ShouldBe("210");
    }

    [Theory(DisplayName = "Nothing is posted once the tie is scored or gone")]
    [InlineData(true, TestDisplayName = "Scored")]
    [InlineData(false, TestDisplayName = "Untied")]
    public async Task NotifyAsync_ShouldPostNothing_WhenTieIsSettled(bool scored)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tie, _) = await SeedAsync(null, ct);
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

    [Theory(DisplayName = "The posted SQL, once filled in, stores both scores")]
    [InlineData(false, TestDisplayName = "Single elimination")]
    [InlineData(true, TestDisplayName = "Bracket side")]
    public async Task NotifyAsync_ShouldPostSqlThatStoresScores(bool hasSide)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tie, _) = await SeedAsync(hasSide ? MatchBracketSide.Losers : null, ct);
        await CreateJob().NotifyAsync(LegacyTournamentId, tie, ct);
        var sql = SqlBlock().Match(_alerts.Single().Body).Groups[1].Value
            .Replace("<SCORE_1>", "30", StringComparison.Ordinal)
            .Replace("<SCORE_2>", "25", StringComparison.Ordinal);

        // Act
        var updated = await _dbContext.Database.ExecuteSqlRawAsync(sql, ct);

        // Assert
        updated.ShouldBe(2);
        var scores = await _dbContext.Database
            .SqlQueryRaw<int>("SELECT tie_breaker_score AS \"Value\" FROM app.match_competitors")
            .ToListAsync(ct);
        scores.ShouldBe([30, 25], ignoreOrder: true);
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

    private NotifyTiedMatchJob CreateJob()
    {
        var handle = new Mock<IDisposable>(MockBehavior.Strict);
        handle.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(p => p.TryAcquireAsync("match-play:500", TimeSpan.FromMinutes(1), It.IsAny<CancellationToken>()))
            .ReturnsAsync(handle.Object);

        return new NotifyTiedMatchJob(_dbContext, locks.Object, _notifier.Object);
    }

    // A final both bowlers finish on the factory's default score.
    private async Task<(TiedMatch Tie, Neba.Api.Features.Bowlers.Domain.Bowler[] Bowlers)> SeedAsync(
        MatchBracketSide? side, CancellationToken ct)
    {
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(legacyId: LegacyTournamentId, seasonId: season.Id);
        var bowlers = new[] { BowlerFactory.Create(legacyId: 1), BowlerFactory.Create(legacyId: 2) };
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.Bowlers.AddRangeAsync(bowlers, ct);
        await _dbContext.Tournaments.AddAsync(tournament, ct);

        foreach (var bowler in bowlers)
        {
            tournament.PutFinalist(MatchPlayDefinitionFactory.Finalist(bowler.Id)).IsError.ShouldBeFalse();
        }

        var matchId = tournament.AddMatch(MatchPlayDefinitionFactory.Match(side: side)).Value;
        tournament.AddMatchCompetitor(matchId, MatchPlayDefinitionFactory.Competitor(bowlers[0].Id, won: true)).IsError.ShouldBeFalse();
        tournament.AddMatchCompetitor(matchId, MatchPlayDefinitionFactory.Competitor(bowlers[1].Id)).IsError.ShouldBeFalse();
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return (new TiedMatch(side?.Value, MatchPlayDefinitionFactory.ValidRound, [bowlers[0].Id, bowlers[1].Id]), bowlers);
    }
}
