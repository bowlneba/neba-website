using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Tournaments")]
public sealed class OilPatternConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private async Task<OilPatternId> SeedPatternAsync(Guid? kegelId = null)
    {
        var oilPattern = OilPatternFactory.Create(kegelId: kegelId);
        await using var context = fixture.CreateDbContext();
        context.OilPatterns.Add(oilPattern);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return oilPattern.Id;
    }

    private async Task<TournamentId> SeedTournamentAsync(OilPatternId oilPatternId)
    {
        await using var context = fixture.CreateDbContext();
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        tournament.AddOilPattern(oilPatternId, TournamentRound.Qualifying);
        context.Seasons.Add(season);
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament.Id;
    }

    private async Task DeletePatternAsync(OilPatternId id)
    {
        await using var context = fixture.CreateDbContext();
        var oilPattern = await context.OilPatterns.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken);
        context.OilPatterns.Remove(oilPattern);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<bool> PatternExistsAsync(OilPatternId id)
    {
        await using var context = fixture.CreateDbContext();
        return await context.OilPatterns.AnyAsync(p => p.Id == id, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Deleting a pattern a tournament uses should be refused by the foreign key")]
    public async Task Delete_ShouldThrow_WhenTournamentUsesPattern()
    {
        // Arrange
        var id = await SeedPatternAsync();
        await SeedTournamentAsync(id);

        // Act
        Task act() => DeletePatternAsync(id);

        // Assert
        await Should.ThrowAsync<ReferenceConstraintException>(act);
        (await PatternExistsAsync(id)).ShouldBeTrue();
    }

    [Fact(DisplayName = "A pattern removed from its tournament should be deletable")]
    public async Task Delete_ShouldSucceed_WhenPatternWasRemovedFromTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedPatternAsync();
        var tournamentId = await SeedTournamentAsync(id);

        await using (var context = fixture.CreateDbContext())
        {
            var tournament = await context.Tournaments
                .Include(t => t.OilPatterns)
                .SingleAsync(t => t.Id == tournamentId, ct);
            context.RemoveRange(tournament.OilPatterns);
            await context.SaveChangesAsync(ct);
        }

        // Act
        await DeletePatternAsync(id);

        // Assert
        (await PatternExistsAsync(id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "Deleting a tournament should remove its link and keep the pattern")]
    public async Task DeleteTournament_ShouldRemoveLinkAndKeepPattern()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedPatternAsync();
        var tournamentId = await SeedTournamentAsync(id);
        await using var context = fixture.CreateDbContext();
        var tournament = await context.Tournaments.SingleAsync(t => t.Id == tournamentId, ct);
        context.Tournaments.Remove(tournament);

        // Act
        await context.SaveChangesAsync(ct);

        // Assert
        (await PatternExistsAsync(id)).ShouldBeTrue();
        (await context.OilPatterns.AnyAsync(p => p.Id == id && p.Tournaments.Count != 0, ct)).ShouldBeFalse();
    }

    [Fact(DisplayName = "A second save from an old read should be refused")]
    public async Task SaveChanges_ShouldThrow_WhenPatternWasSavedElsewhere()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedPatternAsync();
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        var fromFirst = await first.OilPatterns.SingleAsync(p => p.Id == id, ct);
        var fromSecond = await second.OilPatterns.SingleAsync(p => p.Id == id, ct);
        fromFirst.Update("First", 40, 25m, 3m, 3m, null);
        fromSecond.Update("Second", 40, 25m, 3m, 3m, null);
        await first.SaveChangesAsync(ct);

        // Act
        Task act() => second.SaveChangesAsync(ct);

        // Assert
        await Should.ThrowAsync<DbUpdateConcurrencyException>(act);
    }

    [Fact(DisplayName = "Saving another pattern's Kegel ID on update should violate the unique index")]
    public async Task SaveChanges_ShouldThrow_WhenKegelIdIsTaken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var kegelId = Guid.NewGuid();
        await SeedPatternAsync(kegelId);
        var id = await SeedPatternAsync();
        await using var context = fixture.CreateDbContext();
        var oilPattern = await context.OilPatterns.SingleAsync(p => p.Id == id, ct);
        oilPattern.Update("Copy", 40, 25m, 3m, 3m, kegelId);

        // Act
        Task act() => context.SaveChangesAsync(ct);

        // Assert
        var exception = await Should.ThrowAsync<UniqueConstraintException>(act);
        exception.ConstraintProperties.ShouldContain(nameof(OilPattern.KegelId));
    }
}
