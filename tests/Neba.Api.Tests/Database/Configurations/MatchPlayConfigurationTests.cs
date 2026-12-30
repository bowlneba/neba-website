using Microsoft.EntityFrameworkCore;

using Neba.Api.Database.Configurations;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

using Match = Neba.Api.Features.Tournaments.Domain.Match;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Tournaments.MatchPlay")]
public sealed class MatchPlayConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "Finalists, matches and game scores read back as saved")]
    public async Task SaveMatchPlay_ShouldRoundTripFinalistsMatchesAndScores()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var tournament = await TaxPaySeed.SeedTournamentAsync(fixture, season, new DateOnly(2026, 6, 14), ct);
        var bowlerIds = await TaxPaySeed.SeedBowlersAsync(fixture, 2, ct);

        var winner = TournamentFinalistFactory.Create(bowlerIds[0], 1);
        var loser = TournamentFinalistFactory.Create(bowlerIds[1], null);
        var match = MatchFactory.Create(
            competitors:
            [
                MatchCompetitorFactory.Create(winner.Id, won: true, scores: [new(1, bowlerIds[0], 210), new(2, null, 190)]),
                MatchCompetitorFactory.Create(loser.Id, forfeited: true, forfeitReason: "Left early", scores: []),
            ]);
        var finalMatch = MatchFactory.Create(MatchBracketSide.Final, round: 1);

        await using (var db = fixture.CreateDbContext())
        {
            var saved = await db.Tournaments.SingleAsync(t => t.Id == tournament.Id, ct);
            var tournamentKey = db.Entry(saved).Property<int>(Neba.Api.Database.Configurations.ShadowIdConfiguration.DefaultPropertyName).CurrentValue;

            db.AddRange(winner, loser, match, finalMatch);
            foreach (var child in new object[] { winner, loser, match, finalMatch })
            {
                db.Entry(child).Property(TournamentConfiguration.ForeignKeyName).CurrentValue = tournamentKey;
            }

            await db.SaveChangesAsync(ct);
        }

        // Act
        await using var verify = fixture.CreateDbContext();
        var read = await verify.Tournaments
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .SingleAsync(t => t.Id == tournament.Id, ct);

        // Assert
        read.Finalists.ToDictionary(f => f.BowlerId, f => f.Seed)
            .ShouldBe(new Dictionary<Neba.Api.Features.Bowlers.Domain.BowlerId, int?> { [bowlerIds[0]] = 1, [bowlerIds[1]] = null }, ignoreOrder: true);

        Match headToHead = read.Matches.Single(m => m.BracketSide is null);
        headToHead.Id.ShouldBe(match.Id);
        headToHead.AdvancingCount.ShouldBe((short)1);
        headToHead.Competitors.Single(c => c.Won).Scores.OrderBy(s => s.GameNumber).Select(s => (s.BowlerId, s.Score))
            .ShouldBe([(bowlerIds[0], 210), (null, 190)]);
        headToHead.Competitors.Single(c => c.Forfeited).ForfeitReason.ShouldBe("Left early");

        // Final is stored as 0, which must not come back as "no side".
        read.Matches.Single(m => m.Id == finalMatch.Id).BracketSide.ShouldBe(MatchBracketSide.Final);
    }

    [Fact(DisplayName = "A tie breaker score typed in with SQL may be zero but not negative")]
    public async Task UpdateTieBreakerScore_ShouldRefuseNegative()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var tournament = await TaxPaySeed.SeedTournamentAsync(fixture, season, new DateOnly(2026, 6, 14), ct);
        var bowlerIds = await TaxPaySeed.SeedBowlersAsync(fixture, 1, ct);
        var finalist = TournamentFinalistFactory.Create(bowlerIds[0], 1);
        var match = MatchFactory.Create(competitors: [MatchCompetitorFactory.Create(finalist.Id, won: true, scores: [new(1, bowlerIds[0], 210)])]);

        await using var db = fixture.CreateDbContext();
        var saved = await db.Tournaments.SingleAsync(t => t.Id == tournament.Id, ct);
        var tournamentKey = db.Entry(saved).Property<int>(Neba.Api.Database.Configurations.ShadowIdConfiguration.DefaultPropertyName).CurrentValue;
        db.AddRange(finalist, match);
        foreach (var child in new object[] { finalist, match })
        {
            db.Entry(child).Property(TournamentConfiguration.ForeignKeyName).CurrentValue = tournamentKey;
        }

        await db.SaveChangesAsync(ct);

        // Act
        var zero = await db.Database.ExecuteSqlRawAsync("UPDATE app.match_competitors SET tie_breaker_score = 0", ct);
        var negative = await Should.ThrowAsync<Npgsql.PostgresException>(
            () => db.Database.ExecuteSqlRawAsync("UPDATE app.match_competitors SET tie_breaker_score = -1", ct));

        // Assert
        zero.ShouldBe(1);
        negative.ConstraintName.ShouldBe("ck_match_competitors_tie_breaker_score");
    }

    [Fact(DisplayName = "Two matches with no side cannot share a round and number")]
    public async Task SaveMatches_ShouldRefuseDuplicate_WhenSideIsNull()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var tournament = await TaxPaySeed.SeedTournamentAsync(fixture, season, new DateOnly(2026, 6, 14), ct);
        await using var db = fixture.CreateDbContext();
        var saved = await db.Tournaments.SingleAsync(t => t.Id == tournament.Id, ct);
        var tournamentKey = db.Entry(saved).Property<int>(Neba.Api.Database.Configurations.ShadowIdConfiguration.DefaultPropertyName).CurrentValue;

        Match[] matches = [MatchFactory.Create(), MatchFactory.Create()];
        db.AddRange(matches);
        foreach (var match in matches)
        {
            db.Entry(match).Property(TournamentConfiguration.ForeignKeyName).CurrentValue = tournamentKey;
        }

        // Act & Assert
        await Should.ThrowAsync<EntityFramework.Exceptions.Common.UniqueConstraintException>(() => db.SaveChangesAsync(ct));
    }
}