using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSquads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListSquads;

[IntegrationTest]
[Component("Tournaments")]
public sealed class ListSquadsQueryHandlerTests(AppDbContextFixture fixture)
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

    [Fact(DisplayName = "Squads should come in the order they bowl")]
    public async Task HandleAsync_ShouldOrderSquadsByStart_WhenSeededOutOfOrder()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning.AddHours(4), Morning]);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Select(squad => squad.StartsAt).ShouldBe([Morning, Morning.AddHours(4)]);
        result.Value.Select(squad => squad.Id)
            .ShouldBe(tournament.Squads.OrderBy(squad => squad.BowlingDateTimeUtc).Select(squad => squad.Id));
    }

    [Fact(DisplayName = "A tournament with no squads should give an empty list")]
    public async Task HandleAsync_ShouldReturnEmpty_WhenTournamentHasNoSquads()
    {
        // Arrange
        var tournament = TournamentFactory.Create(seasonId: _season.Id, squads: []);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Squads should still come whatever the tournament's status")]
    public async Task HandleAsync_ShouldReturnSquads_WhateverTheStatus()
    {
        // Arrange
        var tournaments = new List<Tournament>();
        foreach (var status in TournamentStatus.List)
        {
            tournaments.Add(await SeedTournamentAsync([Morning], status));
        }

        // Act
        var results = new List<ErrorOr<IReadOnlyCollection<SquadDto>>>();
        foreach (var tournament in tournaments)
        {
            results.Add(await HandleAsync(tournament.Id));
        }

        // Assert
        results.ShouldAllBe(result => result.Value.Count == 1);
    }

    [Theory(DisplayName = "A squad's start should carry the Eastern offset of its day")]
    [InlineData(1, -5, TestDisplayName = "January")]
    [InlineData(7, -4, TestDisplayName = "July")]
    public async Task HandleAsync_ShouldGiveEasternOffset(int month, int offsetHours)
    {
        // Arrange
        var startsAt = new DateTimeOffset(2025, month, 11, 14, 0, 0, TimeSpan.Zero);
        var tournament = await SeedTournamentAsync([startsAt]);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        var squad = result.Value.Single();
        squad.StartsAt.ShouldBe(startsAt);
        squad.StartsAt.Offset.ShouldBe(TimeSpan.FromHours(offsetHours));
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

    private Task<ErrorOr<IReadOnlyCollection<SquadDto>>> HandleAsync(TournamentId id)
        => new ListSquadsQueryHandler(_dbContext)
            .HandleAsync(new ListSquadsQuery { Id = id }, TestContext.Current.CancellationToken);

    private async Task<Tournament> SeedTournamentAsync(
        IReadOnlyCollection<DateTimeOffset> squadStarts, TournamentStatus? status = null)
    {
        var day = DateOnly.FromDateTime(squadStarts.First().UtcDateTime);
        var tournament = TournamentFactory.Create(
            startDate: day,
            endDate: day.AddDays(1),
            seasonId: _season.Id,
            squads: [.. squadStarts.Select(start => SquadFactory.Create(bowlingDateTime: start))],
            status: status);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }
}