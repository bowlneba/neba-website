using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetTournamentSideCuts;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetTournamentSideCuts;

[IntegrationTest]
[Component("Tournaments")]
public sealed class GetTournamentSideCutsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "HandleAsync returns the tournament's side cuts")]
    public async Task HandleAsync_ShouldReturnSideCuts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var tournament = TournamentFactory.Create(
            seasonId: season.Id, startDate: season.StartDate, endDate: season.StartDate);
        var women = SideCutFactory.Women();
        _ = tournament.SetSideCuts([new(women.Id, 2, 5)]);
        await using (var write = fixture.CreateDbContext())
        {
            write.SideCuts.Add(women);
            write.Tournaments.Add(tournament);
            await write.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var result = await new GetTournamentSideCutsQueryHandler(db)
            .HandleAsync(new GetTournamentSideCutsQuery { TournamentId = tournament.Id }, ct);

        // Assert
        var sideCut = result.Value.SideCuts.Single();
        (sideCut.SideCutId, sideCut.Priority, sideCut.Ratio).ShouldBe((women.Id, 2, 5));
    }

    [Fact(DisplayName = "HandleAsync returns not found for an unknown tournament")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await new GetTournamentSideCutsQueryHandler(db).HandleAsync(
            new GetTournamentSideCutsQuery { TournamentId = TournamentId.New() }, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Code.ShouldBe("Tournament.NotFound");
    }
}
