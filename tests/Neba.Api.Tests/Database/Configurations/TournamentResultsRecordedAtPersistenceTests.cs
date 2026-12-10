using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Tournaments")]
[Collection<AppDbContextFixture>]
public sealed class TournamentResultsRecordedAtPersistenceTests(AppDbContextFixture fixture)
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

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private async Task<Tournament> RoundTripAsync(Tournament tournament, CancellationToken ct)
    {
        await using (var write = fixture.CreateDbContext())
        {
            await write.Tournaments.AddAsync(tournament, ct);
            await write.SaveChangesAsync(ct);
        }

        await using var read = fixture.CreateDbContext();
        return await read.Tournaments.AsNoTracking().SingleAsync(t => t.Id == tournament.Id, ct);
    }

    [Fact(DisplayName = "ResultsRecordedAt should round trip")]
    public async Task ResultsRecordedAt_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var recordedAt = new DateTimeOffset(2026, 11, 2, 15, 30, 45, 123, TimeSpan.Zero).AddTicks(7);
        var tournament = TournamentFactory.Create(
            seasonId: _season.Id, status: TournamentStatus.Completed, resultsRecordedAt: recordedAt);

        // Act
        var loaded = await RoundTripAsync(tournament, ct);

        // Assert
        loaded.ResultsRecordedAt.ShouldBe(tournament.ResultsRecordedAt);
        loaded.ResultsRecordedAt!.Value.ToUniversalTime().ShouldBe(recordedAt.AddTicks(-7).ToUniversalTime());
    }

    [Fact(DisplayName = "ResultsRecordedAt should be null for a tournament whose results were never recorded")]
    public async Task ResultsRecordedAt_ShouldBeNull_WhenNeverRecorded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = TournamentFactory.Create(seasonId: _season.Id, status: TournamentStatus.Completed);

        // Act
        var loaded = await RoundTripAsync(tournament, ct);

        // Assert
        loaded.ResultsRecordedAt.ShouldBeNull();
    }
}
