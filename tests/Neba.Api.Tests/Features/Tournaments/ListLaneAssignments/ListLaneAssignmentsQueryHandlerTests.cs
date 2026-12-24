using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListLaneAssignments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListLaneAssignments;

[IntegrationTest]
[Component("Tournaments")]
public sealed class ListLaneAssignmentsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Morning = new(2025, 10, 4, 13, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private Season _season = null!;
    private int _legacyId;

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

    [Fact(DisplayName = "Squads with nobody in them should still come, in the order they bowl")]
    public async Task HandleAsync_ShouldOrderSquadsByStart_WhenSeededOutOfOrder()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning.AddHours(4), Morning]);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.HasEnded.ShouldBeFalse();
        result.Value.Squads.Select(squad => squad.StartsAt).ShouldBe([Morning, Morning.AddHours(4)]);
        result.Value.Squads.ShouldAllBe(squad => squad.Bowlers.Count == 0);
    }

    [Fact(DisplayName = "Bowlers should be in lane number order")]
    public async Task HandleAsync_ShouldOrderLanesAsNumbers()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        var squadId = tournament.Squads.Single().Id;

        foreach (var lane in new short[] { 10, 2, 1 })
        {
            await SeedRegistrationAsync(squadId, lane, "A");
        }

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().Bowlers.Select(bowler => bowler.LaneNumber).ShouldBe([1, 2, 10]);
    }

    [Fact(DisplayName = "Spots should read A to E, then AA to EE")]
    public async Task HandleAsync_ShouldOrderSpotsByLengthThenLetter()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        var squadId = tournament.Squads.Single().Id;

        foreach (var spot in new[] { "EE", "C", "AA", "E", "A" })
        {
            await SeedRegistrationAsync(squadId, spot.Length == 1 ? (short)5 : (short)6, spot);
        }

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().Bowlers.Select(bowler => bowler.SpotLetter)
            .ShouldBe(["A", "C", "E", "AA", "EE"]);
    }

    [Fact(DisplayName = "Reserved and paid bowlers should both be listed, and a bowler with no lane left out")]
    public async Task HandleAsync_ShouldListEveryBowlerWithALane_PaidOrNot()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        var squadId = tournament.Squads.Single().Id;
        await SeedRegistrationAsync(squadId, 1, "A", RegistrationStatus.Reserved, firstName: "Rita");
        await SeedRegistrationAsync(squadId, 2, "B", RegistrationStatus.Paid, firstName: "Paul");
        await SeedRegistrationAsync(squadId, lane: null, spot: null, firstName: "Nobody");

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().Bowlers.Select(bowler => bowler.BowlerName)
            .ShouldBe(["Rita Doe", "Paul Doe"]);
    }

    [Fact(DisplayName = "Two bowlers on one spot should both show")]
    public async Task HandleAsync_ShouldListBoth_WhenTwoShareASpot()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        var squadId = tournament.Squads.Single().Id;
        await SeedRegistrationAsync(squadId, 3, "A", firstName: "Bea");
        await SeedRegistrationAsync(squadId, 3, "A", firstName: "Al");

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().Bowlers.Select(bowler => bowler.BowlerName).ShouldBe(["Al Doe", "Bea Doe"]);
    }

    [Fact(DisplayName = "Bowlers on one spot should be in last name order, then first name")]
    public async Task HandleAsync_ShouldOrderByLastNameThenFirst_WhenTheyShareASpot()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning]);
        var squadId = tournament.Squads.Single().Id;
        await SeedRegistrationAsync(squadId, 3, "A", firstName: "Al", lastName: "Young");
        await SeedRegistrationAsync(squadId, 3, "A", firstName: "Zed", lastName: "adams");
        await SeedRegistrationAsync(squadId, 3, "A", firstName: "Amy", lastName: "Young");

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Squads.Single().Bowlers.Select(bowler => bowler.BowlerName)
            .ShouldBe(["Zed adams", "Al Young", "Amy Young"]);
    }

    [Theory(DisplayName = "An ended tournament should give no squads")]
    [InlineData("Completed", TestDisplayName = "Completed")]
    [InlineData("Truncated", TestDisplayName = "Truncated")]
    [InlineData("Cancelled", TestDisplayName = "Cancelled")]
    public async Task HandleAsync_ShouldGiveNoSquads_WhenTournamentHasEnded(string status)
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning], TournamentStatus.FromName(status));
        await SeedRegistrationAsync(tournament.Squads.Single().Id, 1, "A");

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.HasEnded.ShouldBeTrue();
        result.Value.Squads.ShouldBeEmpty();
    }

    [Fact(DisplayName = "An unknown tournament should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentDoesNotExist()
    {
        // Arrange

        // Act
        var result = await HandleAsync(TournamentId.New());

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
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
        var squad = result.Value.Squads.Single();
        squad.StartsAt.ShouldBe(startsAt);
        squad.StartsAt.Offset.ShouldBe(TimeSpan.FromHours(offsetHours));
    }

    private Task<ErrorOr<LaneAssignmentsDto>> HandleAsync(TournamentId id)
        => new ListLaneAssignmentsQueryHandler(_dbContext)
            .HandleAsync(new ListLaneAssignmentsQuery { Id = id }, TestContext.Current.CancellationToken);

    private async Task<Tournament> SeedTournamentAsync(
        IReadOnlyCollection<DateTimeOffset> squadStarts, TournamentStatus? status = null)
    {
        var day = DateOnly.FromDateTime(squadStarts.First().UtcDateTime);
        var tournament = TournamentFactory.Create(
            seasonId: _season.Id,
            startDate: day,
            endDate: day.AddDays(1),
            status: status,
            squads: [.. squadStarts.Select(start => SquadFactory.Create(bowlingDateTime: start))]);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task SeedRegistrationAsync(
        SquadId squadId,
        short? lane,
        string? spot,
        RegistrationStatus? status = null,
        string? firstName = null,
        string? lastName = null)
    {
        _legacyId++;
        var bowler = BowlerFactory.Create(name: NameFactory.Create(firstName: firstName, lastName: lastName), legacyId: _legacyId);
        _dbContext.Add(bowler);
        _dbContext.Add(RegistrationFactory.Create(
            squadId,
            bowler.Id,
            status,
            lane is null ? null : LaneAssignmentFactory.Create(lane, spot),
            legacyId: _legacyId,
            hasLane: lane is not null));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}