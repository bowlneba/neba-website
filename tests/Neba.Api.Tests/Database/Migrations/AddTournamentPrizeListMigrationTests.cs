using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using Npgsql;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("Tournaments")]
public sealed class AddTournamentPrizeListMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task<(Tournament Tournament, Bowler Bowler)> SeedAsync()
    {
        await using var context = fixture.CreateDbContext();
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        var bowler = BowlerFactory.Create();
        context.AddRange(season, tournament, bowler);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return (tournament, bowler);
    }

    private async Task<TournamentPrizeList> SaveListAsync(Tournament tournament, BowlerId bowlerId)
    {
        await using var context = fixture.CreateDbContext();
        var list = TournamentPrizeListFactory.CreateSaved(
            [
                SidePrizeDefinitionFactory.Create(bowlerId: bowlerId),
                SidePrizeDefinitionFactory.HighSideCut(bowlerId),
                SidePrizeDefinitionFactory.Ball(bowlerId),
                SidePrizeDefinitionFactory.Ball(bowlerId, BallPrizeReason.Raffle)
            ],
            tournament.Id,
            highSideCutTotal: 50m);
        context.Add(list);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return list;
    }

    [Fact(DisplayName = "A prize list should save and load with its side prizes")]
    public async Task PrizeList_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler) = await SeedAsync();
        var saved = await SaveListAsync(tournament, bowler.Id);

        // Act
        await using var context = fixture.CreateDbContext();
        var list = await context.TournamentPrizeLists.AsNoTracking().Include(l => l.SidePrizes).SingleAsync(ct);

        // Assert
        list.Id.ShouldBe(saved.Id);
        list.TournamentId.ShouldBe(tournament.Id);
        list.HighSideCutTotal.ShouldBe(50m);
        list.SavedAtUtc.ShouldBe(TournamentPrizeListFactory.ValidSavedAtUtc);
        list.SidePrizes.Count.ShouldBe(4);
        list.SidePrizes.Single(p => p.Kind == SidePrizeKind.HighSideCut).Amount.ShouldBe(50m);
        list.SidePrizes.Single(p => p.BallReason == BallPrizeReason.Raffle).BowlerId.ShouldBe(bowler.Id);
    }

    [Fact(DisplayName = "A saved list should save again with rows kept, added and removed")]
    public async Task PrizeList_ShouldSaveChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler) = await SeedAsync();
        await SaveListAsync(tournament, bowler.Id);

        // Act
        await using (var context = fixture.CreateDbContext())
        {
            var list = await context.TournamentPrizeLists.Include(l => l.SidePrizes).SingleAsync(ct);
            var bowlers = new HashSet<BowlerId> { bowler.Id };
            list.ReplaceSidePrizes(
                [SidePrizeDefinitionFactory.Create(bowlerId: bowler.Id, amount: 80m), SidePrizeDefinitionFactory.Ball(bowler.Id)],
                null,
                SidePrizeFactsFactory.Create(bowlerIds: bowlers),
                TournamentPrizeListFactory.ValidSavedAtUtc.AddHours(1)).IsError.ShouldBeFalse();
            await context.SaveChangesAsync(ct);
        }

        // Assert
        await using var read = fixture.CreateDbContext();
        var after = await read.TournamentPrizeLists.AsNoTracking().Include(l => l.SidePrizes).SingleAsync(ct);
        after.SidePrizes.Count.ShouldBe(2);
        after.HighSideCutTotal.ShouldBeNull();
    }

    [Fact(DisplayName = "A tournament should have one prize list")]
    public async Task Index_ShouldAllowOneListPerTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler) = await SeedAsync();
        await SaveListAsync(tournament, bowler.Id);
        await using var context = fixture.CreateDbContext();
        context.Add(TournamentPrizeListFactory.CreateSaved([], tournament.Id));

        // Act
        var second = () => context.SaveChangesAsync(ct);

        // Assert
        await second.ShouldThrowAsync<UniqueConstraintException>();
    }

    [Theory(DisplayName = "The database should refuse a side prize the domain could not make")]
    [InlineData("UPDATE financial.tournament_side_prizes SET kind = 9", "ck_tournament_side_prizes")]
    [InlineData("UPDATE financial.tournament_side_prizes SET ball_reason = 1 WHERE kind = 1",
        "ck_tournament_side_prizes_ball_reason_for_ball")]
    [InlineData("UPDATE financial.tournament_side_prizes SET amount = NULL WHERE kind = 2",
        "ck_tournament_side_prizes_amount_for_cash")]
    [InlineData("UPDATE financial.tournament_side_prizes SET counts_as_earnings = false WHERE kind = 2",
        "ck_tournament_side_prizes_counts_as_earnings")]
    [InlineData("UPDATE financial.tournament_side_prizes SET is_scholarship = true WHERE kind = 1",
        "ck_tournament_side_prizes_scholarship_only_when_counted")]
    [InlineData("UPDATE financial.tournament_prize_lists SET high_side_cut_total = 0",
        "ck_tournament_prize_lists_high_side_cut_total")]
    public async Task CheckConstraints_ShouldRefuse(string sql, string constraint)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler) = await SeedAsync();
        await SaveListAsync(tournament, bowler.Id);
        await using var context = fixture.CreateDbContext();

        // Act
        var update = () => context.Database.ExecuteSqlRawAsync(sql, ct);

        // Assert
        var refused = await update.ShouldThrowAsync<PostgresException>();
        refused.ConstraintName.ShouldNotBeNull();
        refused.ConstraintName.ShouldStartWith(constraint);
    }

    [Fact(DisplayName = "A bowler with a side prize cannot be deleted")]
    public async Task Delete_ShouldKeepBowlerWithSidePrize()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler) = await SeedAsync();
        await SaveListAsync(tournament, bowler.Id);
        await using var context = fixture.CreateDbContext();

        // Act
        var delete = () => context.Database.ExecuteSqlRawAsync("DELETE FROM app.bowlers", ct);

        // Assert
        await delete.ShouldThrowAsync<ReferenceConstraintException>();
    }

    [Fact(DisplayName = "Deleting a tournament should delete its prize list")]
    public async Task Delete_ShouldRemoveListWithTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler) = await SeedAsync();
        await SaveListAsync(tournament, bowler.Id);
        await using var context = fixture.CreateDbContext();

        // Act
        await context.Database.ExecuteSqlRawAsync("DELETE FROM app.tournaments", ct);

        // Assert
        (await context.TournamentPrizeLists.CountAsync(ct)).ShouldBe(0);
        (await context.Set<TournamentSidePrize>().CountAsync(ct)).ShouldBe(0);
    }

    private static TournamentArtifact Copy(TournamentId id, PrizeListCopy copy, int number)
        => TournamentArtifact.CreateFromPrizeList(
            id, copy, TournamentArtifactFactory.CreateFile(path: $"prize-lists/{number}.pdf"),
            new string('a', 64), TournamentArtifactFactory.ValidAddedAtUtc);

    [Fact(DisplayName = "A tournament should hold one of each prize list copy")]
    public async Task Index_ShouldAllowOneOfEachCopy()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, _) = await SeedAsync();
        await using var context = fixture.CreateDbContext();
        context.AddRange(Copy(tournament.Id, PrizeListCopy.Public, 1), Copy(tournament.Id, PrizeListCopy.Usbc, 2));
        await context.SaveChangesAsync(ct);
        context.Add(Copy(tournament.Id, PrizeListCopy.Public, 3));

        // Act
        var second = () => context.SaveChangesAsync(ct);

        // Assert
        await second.ShouldThrowAsync<UniqueConstraintException>();
    }

    [Fact(DisplayName = "The USBC copy cannot be made public")]
    public async Task CheckConstraint_ShouldKeepUsbcCopyStaffOnly()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, _) = await SeedAsync();
        await using var context = fixture.CreateDbContext();
        context.Add(Copy(tournament.Id, PrizeListCopy.Usbc, 1));
        await context.SaveChangesAsync(ct);

        // Act
        var update = () => context.Database.ExecuteSqlRawAsync("UPDATE app.tournament_artifacts SET audience = 1", ct);

        // Assert
        var refused = await update.ShouldThrowAsync<PostgresException>();
        refused.ConstraintName.ShouldBe("ck_tournament_artifacts_usbc_copy_staff_only");
    }
}
