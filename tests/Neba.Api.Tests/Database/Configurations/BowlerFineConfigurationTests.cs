using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Fines")]
public sealed class BowlerFineConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private sealed record Seeded(Bowler Bowler, FineTemplate Template, Tournament Given, Tournament Paid, BowlerFine Fine);

    // The fine is given on one tournament's squad and paid on another's, so each foreign key can be tested alone.
    private async Task<Seeded> SeedAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var season = SeasonFactory.Create();
        var bowler = BowlerFactory.Create();
        var template = FineTemplateFactory.Create();
        var given = TournamentFactory.Create(seasonId: season.Id, squads: [SquadFactory.Create()]);
        var paid = TournamentFactory.Create(seasonId: season.Id, squads: [SquadFactory.Create()]);
        context.Add(season);
        context.Add(bowler);
        context.Add(template);
        context.AddRange(given, paid);
        await context.SaveChangesAsync(ct);

        var fine = BowlerFineFactory.CreatePaid(
            BowlerFineFactory.Create(
                bowler.Id, template, 12.5m, "A note", given.Id, given.Squads.Single().Id),
            tournamentId: paid.Id,
            squadId: paid.Squads.Single().Id);
        context.BowlerFines.Add(fine);
        await context.SaveChangesAsync(ct);

        return new(bowler, template, given, paid, fine);
    }

    [Fact(DisplayName = "A paid fine should read back as it was saved")]
    public async Task Save_ShouldRoundTrip()
    {
        // Arrange
        var seeded = await SeedAsync();
        await using var context = fixture.CreateDbContext();

        // Act
        var fine = await context.BowlerFines.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);

        // Assert
        fine.Id.ShouldBe(seeded.Fine.Id);
        fine.BowlerId.ShouldBe(seeded.Bowler.Id);
        fine.FineTemplateId.ShouldBe(seeded.Template.Id);
        fine.Name.ShouldBe(seeded.Template.Name);
        fine.Amount.ShouldBe(12.5m);
        fine.Note.ShouldBe("A note");
        fine.Status.ShouldBe(FineStatus.Paid);
        fine.GivenTournamentId.ShouldBe(seeded.Given.Id);
        fine.GivenSquadId.ShouldBe(seeded.Given.Squads.Single().Id);
        fine.PaidOn.ShouldBe(seeded.Fine.PaidOn);
        fine.PaidTournamentId.ShouldBe(seeded.Paid.Id);
        fine.PaidSquadId.ShouldBe(seeded.Paid.Squads.Single().Id);
        fine.WaiveReason.ShouldBeNull();
        fine.Version.ShouldBeGreaterThan(0u);
    }

    [Theory(DisplayName = "The database should refuse a row that breaks a fine's rules")]
    [InlineData("amount = 0", "ck_bowler_fines_amount_positive", TestDisplayName = "No amount")]
    [InlineData("paid_on = NULL, paid_tournament_id = NULL, paid_squad_id = NULL", "ck_bowler_fines_paid_on_when_paid", TestDisplayName = "Paid with no date")]
    [InlineData("status = 0", "ck_bowler_fines_paid_on_when_paid", TestDisplayName = "Date while unpaid")]
    [InlineData("waive_reason = 'x'", "ck_bowler_fines_reason_when_waived", TestDisplayName = "Reason while paid")]
    [InlineData("status = 0, paid_on = NULL, paid_squad_id = NULL", "ck_bowler_fines_paid_place_when_paid", TestDisplayName = "Place while unpaid")]
    [InlineData("paid_tournament_id = NULL", "ck_bowler_fines_paid_squad_has_tournament", TestDisplayName = "Squad with no tournament")]
    [InlineData("status = 3, paid_on = NULL, paid_tournament_id = NULL, paid_squad_id = NULL", "ck_bowler_fines_status_known", TestDisplayName = "Unknown status")]
    public async Task Update_ShouldBeRefused_WhenItBreaksACheck(string assignment, string constraint)
    {
        // Arrange
        await SeedAsync();
        await using var context = fixture.CreateDbContext();
#pragma warning disable EF1002 // The assignment comes from the InlineData above
        Task act() => context.Database.ExecuteSqlRawAsync(
            $"UPDATE app.bowler_fines SET {assignment}", TestContext.Current.CancellationToken);
#pragma warning restore EF1002

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(act);

        // Assert
        exception.ConstraintName.ShouldBe(constraint);
    }

    [Fact(DisplayName = "The database should refuse a template with no default amount")]
    public async Task Update_ShouldBeRefused_WhenATemplateHasNoAmount()
    {
        // Arrange
        await SeedAsync();
        await using var context = fixture.CreateDbContext();
        Task act() => context.Database.ExecuteSqlRawAsync(
            "UPDATE app.fine_templates SET default_amount = 0", TestContext.Current.CancellationToken);

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(act);

        // Assert
        exception.ConstraintName.ShouldBe("ck_fine_templates_default_amount_positive");
    }

    [Theory(DisplayName = "Nothing a fine points at should be deletable")]
    [InlineData("bowlers", TestDisplayName = "Bowler")]
    [InlineData("fine_templates", TestDisplayName = "Template")]
    [InlineData("given squad", TestDisplayName = "Squad it was given on")]
    [InlineData("paid squad", TestDisplayName = "Squad it was paid on")]
    [InlineData("given tournament", TestDisplayName = "Tournament it was given at")]
    [InlineData("paid tournament", TestDisplayName = "Tournament it was paid at")]
    public async Task Delete_ShouldBeRefused_WhenAFinePointsAtIt(string target)
    {
        // Arrange
        var seeded = await SeedAsync();
        await using var context = fixture.CreateDbContext();
        await RemoveAsync(context, seeded, target);

        // Act
        Task act() => context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ReferenceConstraintException>(act);
    }

    private static async Task RemoveAsync(AppDbContext context, Seeded seeded, string target)
    {
        var ct = TestContext.Current.CancellationToken;

        object doomed = target switch
        {
            "bowlers" => await context.Bowlers.SingleAsync(bowler => bowler.Id == seeded.Bowler.Id, ct),
            "fine_templates" => await context.FineTemplates.SingleAsync(ct),
            "given tournament" => await context.Tournaments.SingleAsync(t => t.Id == seeded.Given.Id, ct),
            "paid tournament" => await context.Tournaments.SingleAsync(t => t.Id == seeded.Paid.Id, ct),
            _ => (await context.Tournaments.Include(t => t.Squads)
                    .SingleAsync(t => t.Id == (target == "given squad" ? seeded.Given.Id : seeded.Paid.Id), ct))
                .Squads.Single()
        };

        context.Remove(doomed);
    }
}