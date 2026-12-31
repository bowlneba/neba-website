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
public sealed class AddTournamentLineageMigrationTests(AppDbContextFixture fixture)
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

    private async Task<TournamentLineage> SaveLineageAsync(Tournament tournament, LineageFigures? official = null)
    {
        await using var context = fixture.CreateDbContext();
        var lineage = TournamentLineageFactory.CreateWithAmounts(tournament.Id, typedFinalsGames: 14);
        if (official is not null)
        {
            lineage.RecordOfficial(official, TournamentArtifactId.New());
        }

        context.Add(lineage);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return lineage;
    }

    [Fact(DisplayName = "A lineage should save and load with no official figures")]
    public async Task Lineage_ShouldRoundTrip_WithoutOfficialFigures()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync();
        var saved = await SaveLineageAsync(tournament);

        // Act
        await using var context = fixture.CreateDbContext();
        var lineage = await context.TournamentLineages.AsNoTracking().SingleAsync(ct);

        // Assert
        lineage.Id.ShouldBe(saved.Id);
        lineage.TournamentId.ShouldBe(tournament.Id);
        lineage.LineageRate.ShouldBe(TournamentLineageFactory.ValidRate);
        lineage.TrophyDonation.ShouldBe(TournamentLineage.DefaultTrophyDonation);
        lineage.TypedFinalsGames.ShouldBe(14);
        lineage.Official.ShouldBeNull();
    }

    [Fact(DisplayName = "Official figures should save, load and be replaced")]
    public async Task Official_ShouldBeReplaced_OnATrackedLineage()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync();
        var saved = await SaveLineageAsync(tournament, LineageFiguresFactory.Create(gamesPerSquad: null));
        var artifactId = TournamentArtifactId.New();
        var next = LineageFiguresFactory.Create(entries: 80, trophyDonation: null, includesProjection: true);

        // Act
        await using (var context = fixture.CreateDbContext())
        {
            var lineage = await context.TournamentLineages.SingleAsync(ct);
            lineage.Official!.GamesPerSquad.ShouldBeNull();
            lineage.Official.ArtifactId.ShouldBe(saved.Official!.ArtifactId);
            lineage.RecordOfficial(next, artifactId);
            await context.SaveChangesAsync(ct);
        }

        // Assert
        await using var read = fixture.CreateDbContext();
        var after = await read.TournamentLineages.AsNoTracking().SingleAsync(ct);
        after.Official.ShouldBe(next with { ArtifactId = artifactId });
    }

    [Fact(DisplayName = "A tournament should have one lineage")]
    public async Task Index_ShouldAllowOneLineagePerTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync();
        await SaveLineageAsync(tournament);
        await using var context = fixture.CreateDbContext();
        context.Add(TournamentLineageFactory.Create(tournament.Id));

        // Act
        var second = () => context.SaveChangesAsync(ct);

        // Assert
        await second.ShouldThrowAsync<UniqueConstraintException>();
    }

    [Theory(DisplayName = "The database should refuse an amount the domain could not save")]
    [InlineData("UPDATE app.tournament_lineages SET lineage_rate = 0", "ck_tournament_lineages_lineage_rate")]
    [InlineData("UPDATE app.tournament_lineages SET trophy_donation = -1", "ck_tournament_lineages_trophy_donation")]
    [InlineData("UPDATE app.tournament_lineages SET typed_finals_games = -1",
        "ck_tournament_lineages_typed_finals_games")]
    public async Task CheckConstraints_ShouldRefuse(string sql, string constraint)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SaveLineageAsync(await SeedTournamentAsync());
        await using var context = fixture.CreateDbContext();

        // Act
        var update = () => context.Database.ExecuteSqlRawAsync(sql, ct);

        // Assert
        var refused = await update.ShouldThrowAsync<PostgresException>();
        refused.ConstraintName.ShouldBe(constraint);
    }

    [Fact(DisplayName = "Deleting a tournament should delete its lineage")]
    public async Task Delete_ShouldRemoveLineageWithTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SaveLineageAsync(await SeedTournamentAsync());
        await using var context = fixture.CreateDbContext();

        // Act
        await context.Database.ExecuteSqlRawAsync("DELETE FROM app.tournaments", ct);

        // Assert
        (await context.TournamentLineages.CountAsync(ct)).ShouldBe(0);
    }
}
