using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[IntegrationTest]
[Component("Tournaments")]
public sealed class FinalsCutReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Morning = new(2026, 7, 11, 13, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    private Season _season = null!;
    private int _legacyId;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _season = SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    [Fact(DisplayName = "An unknown tournament should be not found")]
    public async Task ReadAsync_ShouldReturnNotFound_WhenTournamentDoesNotExist()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await ReadAsync(id);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Theory(DisplayName = "A tournament with no cut gives the reason")]
    [InlineData("Singles", "Cancelled", 5.0, "Tournament.CancelledHasNoReports", TestDisplayName = "Cancelled")]
    [InlineData("Doubles", "Scheduled", 5.0, "Tournament.NoFinalsCutRule", TestDisplayName = "team type")]
    [InlineData("Singles", "Scheduled", null, "Tournament.NoSquadCutRatio", TestDisplayName = "no squad cut ratio")]
    public async Task ReadAsync_ShouldGiveReason_WhenThereIsNoCut(
        string type, string status, double? ratio, string code)
    {
        // Arrange
        var tournament = await SeedTournamentAsync(
            TournamentType.FromName(type), TournamentStatus.FromName(status), (decimal?)ratio);
        await SeedBowlerAsync(tournament.Squads.Single().Id, [200]);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "A tournament nobody has entered gives the reason")]
    public async Task ReadAsync_ShouldGiveReason_WhenNobodyEntered()
    {
        // Arrange
        var tournament = await SeedTournamentAsync(squadCutRatio: null);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.NoEntriesYet);
    }

    [Fact(DisplayName = "Paid entries count with no scores at all, unpaid ones do not, and side cuts still load")]
    public async Task ReadAsync_ShouldCountPaidEntries_WhenNoScores()
    {
        // Arrange
        var senior = SideCutFactory.Senior();
        _dbContext.Add(senior);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var tournament = await SeedTournamentAsync();
        ((ICollection<TournamentSideCut>)tournament.SideCuts).Add(TournamentSideCutFactory.Create(senior.Id, ratio: 2));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var squadId = tournament.Squads.Single().Id;
        await SeedBowlerAsync(squadId, [], RegistrationStatus.Paid, new DateOnly(1960, 1, 1));
        await SeedBowlerAsync(squadId, [], RegistrationStatus.Paid, new DateOnly(1960, 1, 1));
        await SeedBowlerAsync(squadId, [], RegistrationStatus.Reserved);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        var cut = result.Value.Cut;
        cut.Entries.ShouldBe(2);
        cut.IsProjected.ShouldBeTrue();
        cut.Pools.Single().Entries.ShouldBe(2);
        cut.Pools.Single().Spots.ShouldBe(1);
        result.Value.PoolNames.ShouldBe(["Senior"]);
    }

    [Fact(DisplayName = "A paid bowler with a score is one entry")]
    public async Task ReadAsync_ShouldCountOneEntry_WhenPaidAndScored()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var squadId = tournament.Squads.Single().Id;
        await SeedBowlerAsync(squadId, [200], RegistrationStatus.Paid);
        await SeedBowlerAsync(squadId, [], RegistrationStatus.Paid);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.Cut.Entries.ShouldBe(2);
        result.Value.Cut.IsProjected.ShouldBeFalse();
    }

    [Fact(DisplayName = "The 2026 Tournament of Champions has a cut, though the scores page shows it none")]
    public async Task ReadAsync_ShouldGiveCut_ForChampionsIn2026()
    {
        // Arrange
        var tournament = await SeedTournamentAsync(TournamentType.TournamentOfChampions);
        await SeedBowlerAsync(tournament.Squads.Single().Id, [200]);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.Cut.Field.ShouldBe(16);
    }

    [Fact(DisplayName = "With no finals ratio there is a cut with no at large")]
    public async Task ReadAsync_ShouldGiveNoAtLarge_WhenNoFinalsRatio()
    {
        // Arrange
        var tournament = await SeedTournamentAsync(finalsRatio: null);
        await SeedBowlerAsync(tournament.Squads.Single().Id, [200]);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.Cut.AtLarge.ShouldBeNull();
        result.Value.Cut.FinalistCount.ShouldBe(1);
    }

    [Fact(DisplayName = "Side cuts that share a priority should be one pool under both names")]
    public async Task ReadAsync_ShouldJoinSideCuts_WhenTheyShareAPriority()
    {
        // Arrange
        var senior = SideCutFactory.Senior();
        var superSenior = SideCutFactory.SuperSenior();
        _dbContext.AddRange(senior, superSenior);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var tournament = await SeedTournamentAsync();
        var sideCuts = (ICollection<TournamentSideCut>)tournament.SideCuts;
        sideCuts.Add(TournamentSideCutFactory.Create(senior.Id, priority: 1));
        sideCuts.Add(TournamentSideCutFactory.Create(superSenior.Id, priority: 1));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        await SeedBowlerAsync(tournament.Squads.Single().Id, [200]);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.PoolNames.ShouldBe(["Super Senior / Senior"]);
        result.Value.Cut.Pools.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A bowler with no birth date or gender should be counted as not checked")]
    public async Task ReadAsync_ShouldCountUnknown_WhenTheRecordCannotSay()
    {
        // Arrange
        var senior = SideCutFactory.Senior();
        _dbContext.Add(senior);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var tournament = await SeedTournamentAsync();
        ((ICollection<TournamentSideCut>)tournament.SideCuts).Add(TournamentSideCutFactory.Create(senior.Id));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        await SeedBowlerAsync(tournament.Squads.Single().Id, [200], isRecordComplete: false);

        // Act
        var result = await ReadAsync(tournament.Id);

        // Assert
        result.Value.Cut.UnknownCount.ShouldBe(1);
    }

    private Task<ErrorOr<FinalsCutReading>> ReadAsync(TournamentId id)
        => new FinalsCutReader(_dbContext).ReadAsync(id, TestContext.Current.CancellationToken);

    private async Task<Tournament> SeedTournamentAsync(
        TournamentType? type = null,
        TournamentStatus? status = null,
        decimal? squadCutRatio = 5m,
        decimal? finalsRatio = 5m)
    {
        var date = DateOnly.FromDateTime(Morning.DateTime);
        var tournament = TournamentFactory.Create(
            tournamentType: type,
            startDate: date,
            endDate: date,
            seasonId: _season.Id,
            squads: [SquadFactory.Create(bowlingDateTime: Morning)],
            status: status,
            gamesPerSquad: 1,
            squadCutRatio: squadCutRatio,
            finalsRatio: finalsRatio);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task SeedBowlerAsync(
        SquadId squadId,
        int[] scores,
        RegistrationStatus? registration = null,
        DateOnly? dateOfBirth = null,
        bool isRecordComplete = true)
    {
        _legacyId++;
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Al", lastName: "Bowler" + _legacyId),
            legacyId: _legacyId,
            dateOfBirth: dateOfBirth,
            hasGender: isRecordComplete,
            hasDateOfBirth: isRecordComplete);
        var bowlerId = bowler.Id;
        _dbContext.Add(bowler);

        if (registration is not null)
        {
            _dbContext.Add(RegistrationFactory.Create(squadId, bowlerId, registration, legacyId: _legacyId, hasLane: false));
        }

        _dbContext.AddRange(scores.Select((score, index) =>
            SquadScoreFactory.Create(squadId, bowlerId, (short)(index + 1), score)));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}