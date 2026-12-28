using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetSquadScores;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetSquadScores;

[IntegrationTest]
[Component("Tournaments")]
public sealed class GetSquadScoresQueryHandlerTests(AppDbContextFixture fixture)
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
        var result = await HandleAsync(id, SquadId.New());

        // Assert
        result.FirstError.Code.ShouldBe(TournamentErrors.TournamentNotFound(id).Code);
    }

    [Fact(DisplayName = "A squad of another tournament should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenSquadIsNotInTournament()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var squadId = SquadId.New();

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.FirstError.Code.ShouldBe(TournamentErrors.SquadNotFound(squadId).Code);
    }

    [Fact(DisplayName = "A tournament type that shows no squad scores should give no standings")]
    public async Task HandleAsync_ShouldGiveNoStandings_WhenTournamentShowsNone()
    {
        // Arrange
        var tournament = await SeedTournamentAsync(TournamentType.Doubles);

        // Act
        var result = await HandleAsync(tournament.Id, tournament.Squads.Single().Id);

        // Assert
        result.Value.Standings.ShouldBeNull();
    }

    [Fact(DisplayName = "A squad should come with its own standings")]
    public async Task HandleAsync_ShouldReturnTheSquad_WhenItIsInTheTournament()
    {
        // Arrange
        var tournament = await SeedTournamentAsync(squadStarts: [Morning, Morning.AddHours(4)]);
        var squadId = tournament.Squads.Single(s => s.BowlingDateTimeUtc != Morning).Id;

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Standings.ShouldNotBeNull().SquadId.ShouldBe(squadId);
    }

    private Task<ErrorOr<GetSquadScoresDto>> HandleAsync(TournamentId id, SquadId squadId)
        => new GetSquadScoresQueryHandler(new SquadStandingsReader(_dbContext))
            .HandleAsync(
                new GetSquadScoresQuery { TournamentId = id, SquadId = squadId },
                TestContext.Current.CancellationToken);

    private async Task<Tournament> SeedTournamentAsync(
        TournamentType? type = null, IReadOnlyCollection<DateTimeOffset>? squadStarts = null)
    {
        var tournament = TournamentFactory.Create(
            tournamentType: type,
            startDate: DateOnly.FromDateTime(Morning.Date),
            endDate: DateOnly.FromDateTime(Morning.Date),
            seasonId: _season.Id,
            squads: [.. (squadStarts ?? [Morning]).Select(start => SquadFactory.Create(bowlingDateTime: start))]);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }
}
