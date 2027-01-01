using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Sponsors;
using Neba.TestFactory.Tournaments;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SidePrizeFundConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task<(Tournament Tournament, Bowler Bowler, Sponsor Sponsor)> SeedAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var tournament = TournamentFactory.Create(
            startDate: season.StartDate, endDate: season.StartDate, seasonId: season.Id);
        var bowler = BowlerFactory.Create();
        var sponsor = SponsorFactory.Create();

        await using var context = fixture.CreateDbContext();
        context.AddRange(tournament, bowler, sponsor);
        await context.SaveChangesAsync(ct);

        return (tournament, bowler, sponsor);
    }

    // The fund has a sponsor line, a place and a winner, so each table has a row to break.
    private async Task<SidePrizeFund> SaveFundAsync(Tournament tournament, Bowler bowler, Sponsor sponsor, string? name = null)
    {
        var fund = SidePrizeFundFactory.Create(
            tournament.Id,
            name,
            contributions: [SidePrizeFundContributionDefinitionFactory.Create(sponsor.Id)]);
        var facts = SidePrizeFundFactsFactory.Create(
            bowlers: new Dictionary<BowlerId, SidePrizeFundBowler> { [bowler.Id] = SidePrizeFundBowlerFactory.Create() });
        fund.ReplaceWinners([SidePrizeFundWinnerDefinitionFactory.Create(bowler.Id, isScholarship: true)], facts)
            .IsError.ShouldBeFalse();

        await using var context = fixture.CreateDbContext();
        context.SidePrizeFunds.Add(fund);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return fund;
    }

    [Fact(DisplayName = "A fund should save and load with its sponsors, places and winners")]
    public async Task Fund_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler, sponsor) = await SeedAsync();
        var fund = await SaveFundAsync(tournament, bowler, sponsor);
        await using var db = fixture.CreateDbContext();

        // Act
        var saved = await db.SidePrizeFunds
            .AsNoTracking()
            .Include(f => f.Contributions)
            .Include(f => f.Places)
            .Include(f => f.Winners)
            .SingleAsync(f => f.Id == fund.Id, ct);

        // Assert
        saved.TournamentId.ShouldBe(tournament.Id);
        saved.MaximumAge.ShouldBe(17);
        saved.Total.ShouldBe(100m);
        saved.Contributions.ShouldHaveSingleItem().SponsorId.ShouldBe(sponsor.Id);
        saved.Places.ShouldHaveSingleItem().Amount.ShouldBe(100m);
        var winner = saved.Winners.ShouldHaveSingleItem();
        winner.BowlerId.ShouldBe(bowler.Id);
        winner.IsScholarship.ShouldBeTrue();
    }

    [Theory(DisplayName = "The database should refuse a row that breaks a check constraint")]
    [InlineData("UPDATE financial.side_prize_funds SET maximum_age = NULL", "ck_side_prize_funds_has_rule", TestDisplayName = "No rule")]
    [InlineData("UPDATE financial.side_prize_funds SET neba_money = -1", "ck_side_prize_funds_neba_money", TestDisplayName = "Negative NEBA money")]
    [InlineData("UPDATE financial.side_prize_funds SET maximum_age = 0", "ck_side_prize_funds_ages", TestDisplayName = "Maximum age of zero")]
    [InlineData("UPDATE financial.side_prize_funds SET minimum_age = 18", "ck_side_prize_funds_ages", TestDisplayName = "Ages in the wrong order")]
    [InlineData("UPDATE financial.side_prize_fund_contributions SET amount = 0", "ck_side_prize_fund_contributions_amount", TestDisplayName = "Sponsor amount of zero")]
    [InlineData("UPDATE financial.side_prize_fund_places SET amount = 0", "ck_side_prize_fund_places_amount", TestDisplayName = "Place amount of zero")]
    [InlineData("UPDATE financial.side_prize_fund_places SET place = 0", "ck_side_prize_fund_places_place", TestDisplayName = "Place zero")]
    [InlineData("UPDATE financial.side_prize_fund_winners SET amount = 0", "ck_side_prize_fund_winners_amount", TestDisplayName = "Winner amount of zero")]
    [InlineData("UPDATE financial.side_prize_fund_winners SET place = 0", "ck_side_prize_fund_winners_place", TestDisplayName = "Winner place zero")]
    public async Task CheckConstraint_ShouldRefuseRow(string sql, string constraint)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler, sponsor) = await SeedAsync();
        await SaveFundAsync(tournament, bowler, sponsor);
        await using var db = fixture.CreateDbContext();

        // Act
        var update = async () => await db.Database.ExecuteSqlRawAsync(sql, ct);

        // Assert
        var error = await update.ShouldThrowAsync<PostgresException>();
        error.ConstraintName.ShouldBe(constraint);
    }

    [Theory(DisplayName = "The database should refuse a second row with the same key")]
    [InlineData("INSERT INTO financial.side_prize_fund_contributions (domain_id, side_prize_fund_id, sponsor_id, amount) SELECT '01JA0000000000000000000001', side_prize_fund_id, sponsor_id, amount FROM financial.side_prize_fund_contributions", "ix_side_prize_fund_contributions_side_prize_fund_id_sponsor_id", TestDisplayName = "Sponsor twice")]
    [InlineData("INSERT INTO financial.side_prize_fund_places (domain_id, side_prize_fund_id, place, amount) SELECT '01JA0000000000000000000001', side_prize_fund_id, place, amount FROM financial.side_prize_fund_places", "ix_side_prize_fund_places_side_prize_fund_id_place", TestDisplayName = "Place twice")]
    [InlineData("INSERT INTO financial.side_prize_fund_winners (domain_id, side_prize_fund_id, bowler_id, place, amount, is_scholarship) SELECT '01JA0000000000000000000001', side_prize_fund_id, bowler_id, place, amount, is_scholarship FROM financial.side_prize_fund_winners", "ix_side_prize_fund_winners_side_prize_fund_id_bowler_id", TestDisplayName = "Winner twice")]
    public async Task UniqueIndex_ShouldRefuseDuplicate(string sql, string index)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler, sponsor) = await SeedAsync();
        await SaveFundAsync(tournament, bowler, sponsor);
        await using var db = fixture.CreateDbContext();

        // Act
        var insert = async () => await db.Database.ExecuteSqlRawAsync(sql, ct);

        // Assert
        var error = await insert.ShouldThrowAsync<UniqueConstraintException>();
        error.ConstraintName.ShouldBe(index);
    }

    [Fact(DisplayName = "A tournament should not have two funds with one name")]
    public async Task Save_ShouldBeRefused_WhenNameRepeats()
    {
        // Arrange
        var (tournament, bowler, sponsor) = await SeedAsync();
        await SaveFundAsync(tournament, bowler, sponsor, "Youth");

        // Act
        var save = async () => await SaveFundAsync(tournament, bowler, sponsor, "Youth");

        // Assert
        await save.ShouldThrowAsync<UniqueConstraintException>();
    }

    [Fact(DisplayName = "Deleting a tournament should remove its funds and keep the sponsor and bowler")]
    public async Task Delete_ShouldRemoveFunds_WhenTournamentIsDeleted()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler, sponsor) = await SeedAsync();
        await SaveFundAsync(tournament, bowler, sponsor);
        await using var db = fixture.CreateDbContext();

        // Act
        db.Tournaments.Remove(await db.Tournaments.SingleAsync(t => t.Id == tournament.Id, ct));
        await db.SaveChangesAsync(ct);

        // Assert
        (await db.SidePrizeFunds.CountAsync(ct)).ShouldBe(0);
        (await db.SidePrizeFunds.SelectMany(f => f.Winners).CountAsync(ct)).ShouldBe(0);
        (await db.Sponsors.CountAsync(ct)).ShouldBe(1);
        (await db.Bowlers.CountAsync(ct)).ShouldBe(1);
    }

    [Theory(DisplayName = "A sponsor or bowler with side fund money cannot be deleted")]
    [InlineData("DELETE FROM app.sponsors", "fk_side_prize_fund_contributions_sponsors_sponsor_id", TestDisplayName = "Delete a sponsor in use")]
    [InlineData("DELETE FROM app.bowlers", "fk_side_prize_fund_winners_bowlers_bowler_id", TestDisplayName = "Delete a winning bowler")]
    public async Task Delete_ShouldBeRefused_WhenMoneyHistoryExists(string sql, string constraint)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, bowler, sponsor) = await SeedAsync();
        await SaveFundAsync(tournament, bowler, sponsor);
        await using var db = fixture.CreateDbContext();

        // Act
        var delete = async () => await db.Database.ExecuteSqlRawAsync(sql, ct);

        // Assert
        var error = await delete.ShouldThrowAsync<ReferenceConstraintException>();
        error.ConstraintName.ShouldBe(constraint);
    }
}