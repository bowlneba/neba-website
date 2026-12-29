using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

/// <summary>Seeds the tournaments the artifact handlers work on.</summary>
public abstract class TournamentArtifactDatabaseTestBase(AppDbContextFixture fixture) : IAsyncLifetime
{
    private protected AppDbContext DbContext { get; } = fixture.CreateDbContext();

    public virtual async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public virtual async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        await fixture.ResetAsync();
        await DbContext.DisposeAsync();
    }

    private protected AppDbContext NewContext() => fixture.CreateDbContext();

    private protected async Task SaveAsync(params object[] entities)
    {
        await using var context = fixture.CreateDbContext();
        context.AddRange(entities);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private protected async Task<Tournament> SeedTournamentAsync()
    {
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        await SaveAsync(season, tournament);

        return tournament;
    }
}
