using Neba.Api.Database;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[IntegrationTest]
[Component("Tournaments")]
public sealed class FinalsMatchPlayReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    [Theory(DisplayName = "Should read matches and say how much has come over")]
    [InlineData(2, "ComeOver", TestDisplayName = "as many finalists as the highest round")]
    [InlineData(4, "PlayInOnly", TestDisplayName = "fewer finalists than the highest round")]
    public async Task ReadAsync_ShouldReadMatches(int round, string state)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        var first = BowlerFactory.Create(name: NameFactory.Create(lastName: "First"), legacyId: 1);
        var second = BowlerFactory.Create(name: NameFactory.Create(lastName: "Second"), legacyId: 2);
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        tournament.PutFinalist(new(first.Id, 1)).IsError.ShouldBeFalse();
        tournament.PutFinalist(new(second.Id, null)).IsError.ShouldBeFalse();
        var match = tournament.AddMatch(new(null, (short)round, 1, 1, [])).Value;
        tournament.AddMatchCompetitor(match, new(first.Id, true, false, null, [new(1, first.Id, 235)], 40))
            .IsError.ShouldBeFalse();
        tournament.AddMatchCompetitor(match, new(second.Id, false, false, null, [new(1, second.Id, 235)], 32))
            .IsError.ShouldBeFalse();
        _dbContext.AddRange(season, first, second, tournament);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await new FinalsMatchPlayReader(_dbContext).ReadAsync(tournament.Id, ct);

        // Assert
        result.State.ToString().ShouldBe(state);
        result.FieldSize.ShouldBe(round);
        result.Finalists.Select(f => f.Seed).ShouldBe([1, null], ignoreOrder: true);
        var read = result.Matches.ShouldHaveSingleItem();
        read.Tied.Count.ShouldBe(2);
        read.Competitors.Single(c => c.BowlerId == first.Id.Value).TieBreakerScore.ShouldBe(40);
        read.Competitors.Single(c => c.BowlerId == second.Id.Value).Games.ShouldBe([235]);
    }

    [Fact(DisplayName = "A tournament with no match play has none")]
    public async Task ReadAsync_ShouldGiveNone_WhenNoMatches()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await new FinalsMatchPlayReader(_dbContext).ReadAsync(TournamentId.New(), ct);

        // Assert
        result.State.ShouldBe(FinalsMatchPlayState.None);
        result.FieldSize.ShouldBe(0);
    }
}
