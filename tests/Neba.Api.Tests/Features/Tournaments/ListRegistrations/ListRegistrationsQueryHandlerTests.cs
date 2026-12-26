using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.Memberships;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.HallOfFame.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListRegistrations;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.HallOfFame;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListRegistrations;

[IntegrationTest]
[Component("Tournaments")]
public sealed class ListRegistrationsQueryHandlerTests(AppDbContextFixture fixture)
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

    [Fact(DisplayName = "Each row should carry its side cut on the day the squad bowls")]
    public async Task HandleAsync_ShouldPlaceEachBowlerInASideCut()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        // Nine in the evening Eastern, which is already the next day in UTC.
        var evening = new DateTimeOffset(2025, 10, 5, 1, 0, 0, TimeSpan.Zero);
        var tournament = await SeedTournamentAsync([Morning, evening]);
        var squadId = tournament.Squads.Single(squad => squad.BowlingDateTimeUtc == evening).Id;
        var women = SideCutFactory.Women();
        var senior = SideCutFactory.Senior();
        var superSenior = SideCutFactory.SuperSenior();
        _dbContext.AddRange(women, senior, superSenior);
        _ = tournament.SetSideCuts([new(senior.Id, 2, 7), new(women.Id, 2, 7), new(superSenior.Id, 1, 6)]);
        await _dbContext.SaveChangesAsync(ct);

        // Turns 50 the day the squad bowls, the day after, no birth date, and a woman of 30.
        var squadDay = new DateOnly(2025, 10, 4);
        var fifty = BowlerFactory.Create(legacyId: ++_legacyId, dateOfBirth: squadDay.AddYears(-50));
        var fortyNine = BowlerFactory.Create(legacyId: ++_legacyId, dateOfBirth: squadDay.AddYears(-50).AddDays(1));
        var unknown = BowlerFactory.Create(legacyId: ++_legacyId, hasGender: false, hasDateOfBirth: false);
        var woman = BowlerFactory.Create(legacyId: ++_legacyId, gender: Gender.Female, dateOfBirth: squadDay.AddYears(-30));
        _dbContext.AddRange(fifty, fortyNine, unknown, woman);
        await _dbContext.SaveChangesAsync(ct);
        foreach (var bowler in new[] { fifty, fortyNine, unknown, woman })
        {
            await SeedRegistrationAsync(squadId, bowler);
        }

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.SideCuts.Select(s => (s.SideCutId, s.Name, s.Priority, s.Ratio, s.DisplayOrder))
            .ShouldBe(
            [
                (superSenior.Id, "Super Senior", 1, 6, 2),
                (women.Id, "Women", 2, 7, 1),
                (senior.Id, "Senior", 2, 7, 3)
            ]);
        result.Value.SideCuts.Select(s => s.Color).ShouldBe(["#008000", "#FFC0CB", "#0000FF"]);
        var rows = result.Value.Registrations.ToDictionary(r => r.BowlerId);
        (rows[fifty.Id].SideCutId, rows[fifty.Id].SideCutUnknown).ShouldBe((senior.Id, false));
        (rows[fortyNine.Id].SideCutId, rows[fortyNine.Id].SideCutUnknown).ShouldBe(((SideCutId?)null, false));
        (rows[unknown.Id].SideCutId, rows[unknown.Id].SideCutUnknown).ShouldBe(((SideCutId?)null, true));
        (rows[woman.Id].SideCutId, rows[woman.Id].SideCutUnknown).ShouldBe((women.Id, false));
    }

    [Theory(DisplayName = "A re-entry should need this squad and an earlier one both paid")]
    [InlineData("Paid", "Paid", true, TestDisplayName = "Both paid")]
    [InlineData("Reserved", "Paid", false, TestDisplayName = "Earlier one not paid")]
    [InlineData("Paid", "Reserved", false, TestDisplayName = "This one not paid")]
    public async Task HandleAsync_ShouldMarkReentry_OnlyWhenBothArePaid(string earlier, string current, bool expected)
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning, Morning.AddHours(4)]);
        var squads = tournament.Squads.OrderBy(squad => squad.BowlingDateTimeUtc).ToArray();
        var bowler = await SeedBowlerAsync();
        await SeedRegistrationAsync(squads[0].Id, bowler, RegistrationStatus.FromName(earlier));
        await SeedRegistrationAsync(squads[1].Id, bowler, RegistrationStatus.FromName(current));

        // Act
        var result = await HandleAsync(tournament.Id, squads[1].Id);

        // Assert
        result.Value.Registrations.Single().IsReentry.ShouldBe(expected);
    }

    [Fact(DisplayName = "Another bowler's earlier squad should not make a re-entry")]
    public async Task HandleAsync_ShouldNotMarkReentry_WhenSomeoneElseBowledEarlier()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning, Morning.AddHours(4)]);
        var squads = tournament.Squads.OrderBy(squad => squad.BowlingDateTimeUtc).ToArray();
        await SeedRegistrationAsync(squads[0].Id, await SeedBowlerAsync());
        await SeedRegistrationAsync(squads[1].Id, await SeedBowlerAsync());

        // Act
        var result = await HandleAsync(tournament.Id, squads[1].Id);

        // Assert
        result.Value.Registrations.Single().IsReentry.ShouldBeFalse();
    }

    [Fact(DisplayName = "A row should carry its registration's and bowler's IDs")]
    public async Task HandleAsync_ShouldGiveTheIds_WhenABowlerIsRegistered()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        var bowler = await SeedBowlerAsync();
        await SeedRegistrationAsync(squadId, bowler);
        var registration = await _dbContext.Registrations.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        var row = result.Value.Registrations.Single();
        row.Id.ShouldBe(registration.Id);
        row.BowlerId.ShouldBe(bowler.Id);
    }

    [Fact(DisplayName = "Lanes should be in number order")]
    public async Task HandleAsync_ShouldOrderLanesAsNumbers()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        foreach (var lane in new short[] { 10, 2, 1 })
        {
            await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), lane: lane, spot: "A");
        }

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Registrations.Select(registration => registration.LaneNumber).ShouldBe([1, 2, 10]);
    }

    [Fact(DisplayName = "Spots should read A to Z, then the doubled letters, lane by lane")]
    public async Task HandleAsync_ShouldOrderSpotsByLengthThenLetter()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        foreach (var (lane, spot) in new (short, string)[] { (6, "EE"), (5, "C"), (6, "AA"), (5, "A") })
        {
            await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), lane: lane, spot: spot);
        }

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Registrations.Select(registration => registration.SpotLetter).ShouldBe(["A", "C", "AA", "EE"]);
    }

    [Fact(DisplayName = "Two bowlers on one spot should both show, by last then first name")]
    public async Task HandleAsync_ShouldListBoth_WhenTwoShareASpot()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        foreach (var (first, last) in new[] { ("Al", "Young"), ("Zed", "adams"), ("Amy", "Young") })
        {
            await SeedRegistrationAsync(squadId, await SeedBowlerAsync(first, last), lane: 3, spot: "A");
        }

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Registrations.Select(registration => registration.BowlerName)
            .ShouldBe(["Zed adams", "Al Young", "Amy Young"]);
    }

    [Fact(DisplayName = "Bowlers with no lane should come last, by last name")]
    public async Task HandleAsync_ShouldListBowlersWithNoLaneLast()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync("Al", "Young"));
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync("Zed", "Adams"));
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync("Bo", "Zimmer"), lane: 1, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        var rows = result.Value.Registrations.ToArray();
        rows.Select(row => row.BowlerName).ShouldBe(["Bo Zimmer", "Zed Adams", "Al Young"]);
        rows.Skip(1).ShouldAllBe(row => row.LaneNumber == null && row.SpotLetter == null);
    }

    [Fact(DisplayName = "Reserved and paid bowlers should carry their status name")]
    public async Task HandleAsync_ShouldGiveEachStatusName()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), RegistrationStatus.Reserved, 1, "A");
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), RegistrationStatus.Paid, 2, "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Registrations.Select(row => row.Status).ShouldBe(["Reserved", "Paid"]);
    }

    [Fact(DisplayName = "A membership bought with the registration should be marked, and only then")]
    public async Task HandleAsync_ShouldMarkABoughtMembership()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        var buyer = await SeedBowlerAsync(withMembership: true);
        await SeedRegistrationAsync(squadId, buyer, lane: 1, spot: "A", membershipId: buyer.Memberships.Single().Id);
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), lane: 2, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Registrations.Select(row => row.BoughtMembership).ShouldBe([true, false]);
    }

    [Theory(DisplayName = "A Hall of Famer should be marked, whatever the category")]
    [InlineData(1, TestDisplayName = "Superior Performance")]
    [InlineData(2, TestDisplayName = "Meritorious Service")]
    [InlineData(4, TestDisplayName = "Friend of NEBA")]
    public async Task HandleAsync_ShouldMarkAHallOfFamer(int category)
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        var bowler = await SeedBowlerAsync();
        await SeedInductionAsync(bowler, HallOfFameCategory.FromValue(category).Single(), 2024);
        await SeedRegistrationAsync(squadId, bowler, lane: 1, spot: "A");
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), lane: 2, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Registrations.Select(row => row.HallOfFame).ShouldBe([true, false]);
    }

    [Fact(DisplayName = "A bowler inducted twice should show once")]
    public async Task HandleAsync_ShouldListOnce_WhenInductedTwice()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        var bowler = await SeedBowlerAsync();
        await SeedInductionAsync(bowler, HallOfFameCategory.SuperiorPerformance, 2023);
        await SeedInductionAsync(bowler, HallOfFameCategory.MeritoriousService, 2024);
        await SeedRegistrationAsync(squadId, bowler, lane: 1, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Registrations.Single().HallOfFame.ShouldBeTrue();
    }

    [Fact(DisplayName = "A later squad or another tournament should not make a re-entry")]
    public async Task HandleAsync_ShouldNotMarkReentry_ForALaterSquadOrAnotherTournament()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning, Morning.AddHours(4)]);
        var other = await SeedTournamentAsync([Morning.AddHours(-2)]);
        var squads = tournament.Squads.OrderBy(squad => squad.BowlingDateTimeUtc).ToArray();
        var bowler = await SeedBowlerAsync();
        await SeedRegistrationAsync(squads[0].Id, bowler);
        await SeedRegistrationAsync(squads[1].Id, bowler);
        await SeedRegistrationAsync(other.Squads.Single().Id, bowler);

        // Act
        var result = await HandleAsync(tournament.Id, squads[0].Id);

        // Assert
        result.Value.Registrations.Single().IsReentry.ShouldBeFalse();
    }

    [Theory(DisplayName = "Every pair of the center should show, open or closed")]
    [InlineData("Open", TestDisplayName = "Open")]
    [InlineData("Closed", TestDisplayName = "Closed")]
    public async Task HandleAsync_ShouldShowEveryPair_WhenTheCenterHasLanes(string status)
    {
        // Arrange
        var center = Center(BowlingCenterStatus.FromName(status), (1, 10));
        var (tournament, squadId) = await SeedOneSquadAsync(center: center);
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), lane: 3, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.LanePairs.Select(pair => pair.FirstLane).ShouldBe([1, 3, 5, 7, 9]);
        result.Value.LanePairs.ShouldAllBe(pair => pair.MaxBowlers == 6);
        result.Value.AllPairsKnown.ShouldBeTrue();
    }

    [Fact(DisplayName = "A center with two ranges should show neither gap nor extra pairs")]
    public async Task HandleAsync_ShouldShowBothRanges()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync(center: Center(null, (1, 10), (21, 30)));

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.LanePairs.Select(pair => pair.FirstLane).ShouldBe([1, 3, 5, 7, 9, 21, 23, 25, 27, 29]);
    }

    [Fact(DisplayName = "A bowler outside the stored lanes should still get a pair")]
    public async Task HandleAsync_ShouldAddThePair_WhenABowlerIsOutsideTheRanges()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync(center: Center(null, (1, 10)));
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), lane: 14, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.LanePairs.Select(pair => pair.FirstLane).ShouldBe([1, 3, 5, 7, 9, 13]);
    }

    [Fact(DisplayName = "A singles pair in a 32 lane center should hold 5")]
    public async Task HandleAsync_ShouldHoldFive_WhenTheCenterHas32Lanes()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync(center: Center(null, (1, 32)));

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.LanePairs.Count.ShouldBe(16);
        result.Value.LanePairs.ShouldAllBe(pair => pair.MaxBowlers == 5);
    }

    [Fact(DisplayName = "A doubles pair in a 32 lane center should hold 4")]
    public async Task HandleAsync_ShouldHoldFour_WhenDoublesInA32LaneCenter()
    {
        // Arrange
        var tournament = await SeedTournamentAsync(
            [Morning], tournamentType: TournamentType.Doubles, center: Center(null, (1, 32)));

        // Act
        var result = await HandleAsync(tournament.Id, tournament.Squads.Single().Id);

        // Assert
        result.Value.LanePairs.ShouldAllBe(pair => pair.MaxBowlers == 4);
    }

    [Fact(DisplayName = "With no center, only pairs in use should show, with no most")]
    public async Task HandleAsync_ShouldShowOnlyPairsInUse_WhenThereIsNoCenter()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync();
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), lane: 4, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        var pair = result.Value.LanePairs.Single();
        pair.FirstLane.ShouldBe(3);
        pair.MaxBowlers.ShouldBeNull();
        result.Value.AllPairsKnown.ShouldBeFalse();
    }

    [Fact(DisplayName = "A center with no stored lanes should be treated as no center")]
    public async Task HandleAsync_ShouldShowOnlyPairsInUse_WhenTheCenterHasNoLanes()
    {
        // Arrange
        var center = Center(null, (1, 10));
        var (tournament, squadId) = await SeedOneSquadAsync(center: center);
        await _dbContext.Database.ExecuteSqlRawAsync("DELETE FROM app.bowling_center_lanes", TestContext.Current.CancellationToken);
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), lane: 4, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.LanePairs.Single().MaxBowlers.ShouldBeNull();
        result.Value.AllPairsKnown.ShouldBeFalse();
    }

    [Fact(DisplayName = "A squad with nobody in it should give every pair")]
    public async Task HandleAsync_ShouldGiveEveryPair_WhenNobodyIsRegistered()
    {
        // Arrange
        var (tournament, squadId) = await SeedOneSquadAsync(center: Center(null, (1, 4)));

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Registrations.ShouldBeEmpty();
        result.Value.LanePairs.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Another squad's bowlers should be left out")]
    public async Task HandleAsync_ShouldLeaveOutOtherSquads()
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning, Morning.AddHours(4)]);
        var squads = tournament.Squads.OrderBy(squad => squad.BowlingDateTimeUtc).ToArray();
        await SeedRegistrationAsync(squads[1].Id, await SeedBowlerAsync(), lane: 1, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squads[0].Id);

        // Assert
        result.Value.Registrations.ShouldBeEmpty();
    }

    [Theory(DisplayName = "An ended tournament should answer the same as a scheduled one")]
    [InlineData("Completed", TestDisplayName = "Completed")]
    [InlineData("Truncated", TestDisplayName = "Truncated")]
    [InlineData("Cancelled", TestDisplayName = "Cancelled")]
    public async Task HandleAsync_ShouldStillList_WhenTournamentHasEnded(string status)
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning], status: TournamentStatus.FromName(status));
        var squadId = tournament.Squads.Single().Id;
        await SeedRegistrationAsync(squadId, await SeedBowlerAsync(), lane: 1, spot: "A");

        // Act
        var result = await HandleAsync(tournament.Id, squadId);

        // Assert
        result.Value.Registrations.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "An unknown tournament, unknown squad or another tournament's squad should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTheSquadIsNotInTheTournament()
    {
        // Arrange
        var (tournament, _) = await SeedOneSquadAsync();
        var (_, otherSquadId) = await SeedOneSquadAsync();

        // Act
        var unknownTournament = await HandleAsync(TournamentId.New(), otherSquadId);
        var unknownSquad = await HandleAsync(tournament.Id, SquadId.New());
        var otherSquad = await HandleAsync(tournament.Id, otherSquadId);

        // Assert
        unknownTournament.FirstError.Type.ShouldBe(ErrorType.NotFound);
        unknownSquad.FirstError.Type.ShouldBe(ErrorType.NotFound);
        otherSquad.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    private Task<ErrorOr<SquadRegistrationsDto>> HandleAsync(TournamentId tournamentId, SquadId squadId)
        => new ListRegistrationsQueryHandler(_dbContext).HandleAsync(
            new ListRegistrationsQuery { TournamentId = tournamentId, SquadId = squadId },
            TestContext.Current.CancellationToken);

    private static BowlingCenter Center(BowlingCenterStatus? status, params (int Start, int End)[] ranges)
        => BowlingCenterFactory.Create(
            status: status,
            lanes: LaneConfigurationFactory.Create(
                [.. ranges.Select(range => LaneRangeFactory.Create(range.Start, range.End))]));

    private async Task<(Tournament Tournament, SquadId SquadId)> SeedOneSquadAsync(BowlingCenter? center = null)
    {
        var tournament = await SeedTournamentAsync([Morning], center: center);

        return (tournament, tournament.Squads.Single().Id);
    }

    private async Task<Tournament> SeedTournamentAsync(
        IReadOnlyCollection<DateTimeOffset> squadStarts,
        TournamentType? tournamentType = null,
        BowlingCenter? center = null,
        TournamentStatus? status = null)
    {
        if (center is not null)
        {
            _dbContext.Add(center);
            await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var day = DateOnly.FromDateTime(squadStarts.First().UtcDateTime);
        var tournament = TournamentFactory.Create(
            tournamentType: tournamentType,
            startDate: day,
            endDate: day.AddDays(1),
            bowlingCenterId: center?.CertificationNumber,
            seasonId: _season.Id,
            squads: [.. squadStarts.Select(start => SquadFactory.Create(bowlingDateTime: start))],
            status: status);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task SeedInductionAsync(Bowler bowler, HallOfFameCategory category, int year)
    {
        _dbContext.Add(HallOfFameInductionFactory.Create(year: year, bowlerId: bowler.Id, categories: [category]));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<Bowler> SeedBowlerAsync(string? firstName = null, string? lastName = null, bool withMembership = false)
    {
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: firstName, lastName: lastName), legacyId: ++_legacyId);

        if (withMembership)
        {
            bowler.AddMembership(MembershipType.New, new DateOnly(2025, 1, 1)).IsError.ShouldBeFalse();
        }

        _dbContext.Add(bowler);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    private async Task SeedRegistrationAsync(
        SquadId squadId, Bowler bowler, RegistrationStatus? status = null, short? lane = null, string? spot = null,
        BowlerMembershipId? membershipId = null)
    {
        _dbContext.Add(RegistrationFactory.Create(
            squadId,
            bowler.Id,
            status,
            lane is null ? null : LaneAssignmentFactory.Create(lane, spot),
            membershipId,
            legacyId: ++_legacyId,
            hasLane: lane is not null));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}