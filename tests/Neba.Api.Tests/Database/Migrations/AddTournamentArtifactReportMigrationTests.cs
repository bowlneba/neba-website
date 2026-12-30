using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using Npgsql;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("Tournaments")]
public sealed class AddTournamentArtifactReportMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task<Tournament> SeedTournamentAsync()
    {
        await using var context = fixture.CreateDbContext();
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        context.AddRange(season, tournament);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private static TournamentArtifact Upload(TournamentId id, int number)
        => TournamentArtifactFactory.Create(
            tournamentId: id,
            file: TournamentArtifactFactory.CreateFile(path: $"uploads/{number}.pdf"));

    private static TournamentArtifact Saved(TournamentId id, FinalsReport report, int number)
        => TournamentArtifactFactory.CreateFromReport(
            id, report, TournamentArtifactFactory.CreateFile(path: $"tournaments/artifacts/reports/{number}.pdf"));

    [Fact(DisplayName = "A tournament should hold one copy of each report and any number of uploads")]
    public async Task Index_ShouldAllowOneCopyOfEachReport()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync();
        await using var context = fixture.CreateDbContext();
        context.AddRange(
            Upload(tournament.Id, 1),
            Upload(tournament.Id, 2),
            Saved(tournament.Id, FinalsReport.CutSheet, 3),
            Saved(tournament.Id, FinalsReport.Bracket, 4));
        await context.SaveChangesAsync(ct);
        context.Add(Saved(tournament.Id, FinalsReport.CutSheet, 5));

        // Act
        var second = () => context.SaveChangesAsync(ct);

        // Assert
        await second.ShouldThrowAsync<UniqueConstraintException>();
    }

    [Fact(DisplayName = "A recap sheet should not be kept as a copy")]
    public async Task CheckConstraint_ShouldRefuseAReportThatIsNeverSaved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync();
        await using var context = fixture.CreateDbContext();
        context.Add(Saved(tournament.Id, FinalsReport.CutSheet, 1));
        await context.SaveChangesAsync(ct);

        // Act
        var update = () => context.Database.ExecuteSqlRawAsync("UPDATE app.tournament_artifacts SET report = 3", ct);

        // Assert
        var refused = await update.ShouldThrowAsync<PostgresException>();
        refused.ConstraintName.ShouldBe("ck_tournament_artifacts_report_saved");
    }

    [Fact(DisplayName = "A replaced file should be saved in place of the old one")]
    public async Task ReplaceFile_ShouldPersist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync();
        await using (var context = fixture.CreateDbContext())
        {
            var saved = Saved(tournament.Id, FinalsReport.CutSheet, 1);
            saved.MarkOutdated(TournamentArtifactFactory.ValidAddedAtUtc);
            context.Add(saved);
            await context.SaveChangesAsync(ct);
        }

        // Act
        await using (var context = fixture.CreateDbContext())
        {
            var artifact = await context.Set<TournamentArtifact>().SingleAsync(ct);
            artifact.ReplaceFile(
                TournamentArtifactFactory.CreateFile(path: "tournaments/artifacts/reports/2.pdf"),
                TournamentArtifactFactory.ValidAddedAtUtc.AddHours(1));
            await context.SaveChangesAsync(ct);
        }

        // Assert
        await using var read = fixture.CreateDbContext();
        var after = await read.Set<TournamentArtifact>().AsNoTracking().SingleAsync(ct);
        after.File.Path.ShouldBe("tournaments/artifacts/reports/2.pdf");
        after.Report.ShouldBe(FinalsReport.CutSheet);
        after.OutdatedAtUtc.ShouldBeNull();
    }
}