using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Tournaments")]
public sealed class TournamentFinalsSettingsPersistenceTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private Season _season = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _season = SeasonFactory.Create();

        await using var context = fixture.CreateDbContext();
        await context.Seasons.AddAsync(_season, TestContext.Current.CancellationToken);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "The finals ratio and format should round trip")]
    public async Task FinalsSettings_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = TournamentFactory.Create(
            seasonId: _season.Id, finalsRatio: 4.5m, finalsFormat: FinalsFormat.Eliminator);
        await using (var write = fixture.CreateDbContext())
        {
            await write.Tournaments.AddAsync(tournament, ct);
            await write.SaveChangesAsync(ct);
        }

        // Act
        await using var read = fixture.CreateDbContext();
        var loaded = await read.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct);

        // Assert
        loaded.FinalsRatio.ShouldBe(4.5m);
        loaded.FinalsFormat.ShouldBe(FinalsFormat.Eliminator);
    }

    [Fact(DisplayName = "A finals ratio below 1 should be refused by the database")]
    public async Task FinalsRatioConstraint_ShouldRejectZero()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        context.Tournaments.Add(TournamentFactory.Create(seasonId: _season.Id));
        await context.SaveChangesAsync(ct);
        Task<int> Update() => context.Database.ExecuteSqlRawAsync("UPDATE app.tournaments SET finals_ratio = 0", ct);

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(Update);

        // Assert
        exception.ConstraintName.ShouldBe("ck_tournaments_finals_ratio");
    }
}
