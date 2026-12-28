using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSquadScores;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListSquadScores;

[IntegrationTest]
[Component("Tournaments")]
public sealed class ListSquadScoresQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Morning = new(2025, 10, 4, 13, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private Season _season = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _season = SeasonFactory.Create(startDate: new DateOnly(2025, 1, 1), endDate: new DateOnly(2025, 12, 31));
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    [Fact(DisplayName = "An unknown tournament should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentDoesNotExist()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "A tournament's squads should come from its standings")]
    public async Task HandleAsync_ShouldReturnTheSquads_WhenTournamentShowsScores()
    {
        // Arrange
        var tournament = TournamentFactory.Create(
            startDate: DateOnly.FromDateTime(Morning.Date),
            endDate: DateOnly.FromDateTime(Morning.Date),
            seasonId: _season.Id,
            squads: [SquadFactory.Create(bowlingDateTime: Morning)]);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().SquadId.ShouldBe(tournament.Squads.Single().Id);
    }

    private Task<ErrorOr<SquadScoresDto>> HandleAsync(TournamentId id)
        => new ListSquadScoresQueryHandler(new SquadStandingsReader(_dbContext))
            .HandleAsync(new ListSquadScoresQuery { Id = id }, TestContext.Current.CancellationToken);
}
