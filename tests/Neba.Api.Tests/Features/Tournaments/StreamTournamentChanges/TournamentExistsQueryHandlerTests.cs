using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.StreamTournamentChanges;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.StreamTournamentChanges;

[IntegrationTest]
[Component("Tournaments")]
public sealed class TournamentExistsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Fact(DisplayName = "A tournament that exists should be found")]
    public async Task HandleAsync_ShouldReturnTrue_WhenTournamentExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        dbContext.Add(season);
        dbContext.Add(tournament);
        await dbContext.SaveChangesAsync(ct);

        // Act
        var result = await new TournamentExistsQueryHandler(dbContext)
            .HandleAsync(new TournamentExistsQuery { Id = tournament.Id }, ct);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "An unknown tournament should not be found")]
    public async Task HandleAsync_ShouldReturnFalse_WhenTournamentDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        // Act
        var result = await new TournamentExistsQueryHandler(dbContext)
            .HandleAsync(new TournamentExistsQuery { Id = TournamentId.New() }, ct);

        // Assert
        result.ShouldBeFalse();
    }
}
