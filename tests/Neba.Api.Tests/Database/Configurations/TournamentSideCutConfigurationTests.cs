using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Tournaments")]
public sealed class TournamentSideCutConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "A tournament's side cuts load with each side cut and its criteria")]
    public async Task Load_ShouldReturnSideCutsAndCriteria()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var tournament = TournamentFactory.Create(
            seasonId: season.Id, startDate: season.StartDate, endDate: season.StartDate);
        var senior = SideCutFactory.Senior();
        var women = SideCutFactory.Women();

        // EF adds to a collection navigation through ICollection, so the backing field must allow it.
        var sideCuts = (ICollection<TournamentSideCut>)tournament.SideCuts;
        sideCuts.Add(TournamentSideCutFactory.Create(senior.Id, priority: 2, ratio: 6));
        sideCuts.Add(TournamentSideCutFactory.Create(women.Id, priority: 1, ratio: 8));

        await using (var write = fixture.CreateDbContext())
        {
            write.SideCuts.AddRange(senior, women);

            // The season is already stored.
            write.Tournaments.Add(tournament);
            await write.SaveChangesAsync(ct);
        }

        // Act
        await using var db = fixture.CreateDbContext();
        var saved = await db.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == tournament.Id)
            .SelectMany(t => t.SideCuts)
            .Include(s => s.SideCut).ThenInclude(s => s.CriteriaGroups).ThenInclude(g => g.Criteria)
            .OrderBy(s => s.Priority)
            .ToListAsync(ct);

        // Assert
        saved.Select(s => (s.SideCutId, s.Priority, s.Ratio))
            .ShouldBe([(women.Id, 1, 8), (senior.Id, 2, 6)]);
        saved[0].SideCut.CriteriaGroups.Single().Criteria.Single().GenderRequirement.ShouldNotBeNull();
        saved[1].SideCut.CriteriaGroups.Single().Criteria.Single().MinimumAge.ShouldBe(50);
        saved[1].SideCut.DisplayOrder.ShouldBe(3);
    }
}
