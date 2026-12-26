using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentSideCutRulesTests
{
    private static readonly SideCut Women = SideCutFactory.Women();
    private static readonly SideCut SuperSenior = SideCutFactory.SuperSenior();
    private static readonly SideCut Senior = SideCutFactory.Senior();
    private static readonly IReadOnlyCollection<SideCut> Defined = [Women, SuperSenior, Senior];

    private static (SideCutId, int, int)[] Settings(Tournament tournament)
        => [.. tournament.SideCuts.OrderBy(s => s.Priority).ThenBy(s => s.SideCutId.ToString(), StringComparer.Ordinal)
            .Select(s => (s.SideCutId, s.Priority, s.Ratio))];

    private static Tournament WithStartingSideCuts(TournamentType type, int? legacyId = null)
    {
        var tournament = TournamentFactory.Create(tournamentType: type, legacyId: legacyId);
        tournament.UseStartingSideCuts(Defined);
        return tournament;
    }

    private static Error Update(Tournament tournament, TournamentType type)
    {
        var result = tournament.Update(
            tournament.Name, type, tournament.StartDate, tournament.EndDate, tournament.SeasonId,
            tournament.StatsEligible, tournament.EntryFee, tournament.NebaAddedMoney, null, null, null, null, null, null);
        return result.IsError ? result.FirstError : default;
    }

    [Fact(DisplayName = "SetSideCuts should replace the set, changing kept rows in place")]
    public void SetSideCuts_ShouldReplaceSet()
    {
        // Arrange
        var tournament = WithStartingSideCuts(TournamentType.Singles);
        var kept = tournament.SideCuts.Single(s => s.SideCutId == Women.Id);

        // Act
        var result = tournament.SetSideCuts([new(Women.Id, 2, 5)]);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.SideCuts.Single().ShouldBeSameAs(kept);
        Settings(tournament).ShouldBe([(Women.Id, 2, 5)]);
    }

    [Fact(DisplayName = "SetSideCuts should remove every side cut when given none")]
    public void SetSideCuts_ShouldRemoveAll_WhenEmpty()
    {
        // Arrange
        var tournament = WithStartingSideCuts(TournamentType.Singles);

        // Act
        var result = tournament.SetSideCuts([]);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.SideCuts.ShouldBeEmpty();
    }

    [Theory(DisplayName = "SetSideCuts should refuse a finished tournament")]
    [InlineData("Completed", TestDisplayName = "Completed")]
    [InlineData("Truncated", TestDisplayName = "Truncated")]
    [InlineData("Cancelled", TestDisplayName = "Cancelled")]
    public void SetSideCuts_ShouldRefuse_WhenFinished(string status)
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.FromName(status));

        // Act
        var result = tournament.SetSideCuts([]);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.SideCutsLocked);
    }

    [Fact(DisplayName = "SetSideCuts should refuse a team tournament")]
    public void SetSideCuts_ShouldRefuse_WhenTeam()
    {
        // Arrange
        var tournament = TournamentFactory.Create(tournamentType: TournamentType.Doubles);

        // Act
        var result = tournament.SetSideCuts([new(Women.Id, 1, 7)]);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.SideCutsNotAllowedForTeam);
    }

    [Fact(DisplayName = "SetSideCuts should refuse a side cut listed twice")]
    public void SetSideCuts_ShouldRefuse_WhenRepeated()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.SetSideCuts([new(Women.Id, 1, 7), new(Women.Id, 2, 7)]);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.SideCutRepeated);
    }

    [Fact(DisplayName = "SetSideCuts should refuse combined side cuts with different ratios")]
    public void SetSideCuts_ShouldRefuse_WhenCombinedRatiosDiffer()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.SetSideCuts([new(Women.Id, 1, 7), new(Senior.Id, 1, 6)]);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.CombinedSideCutRatiosDiffer);
    }

    [Theory(DisplayName = "SetSideCuts should refuse a priority or ratio out of range and change nothing")]
    [InlineData(0, 7, "Tournament.SideCutPriorityOutOfRange", TestDisplayName = "Priority 0")]
    [InlineData(101, 7, "Tournament.SideCutPriorityOutOfRange", TestDisplayName = "Priority 101")]
    [InlineData(1, 0, "Tournament.SideCutRatioOutOfRange", TestDisplayName = "Ratio 0")]
    [InlineData(1, 101, "Tournament.SideCutRatioOutOfRange", TestDisplayName = "Ratio 101")]
    public void SetSideCuts_ShouldRefuse_WhenOutOfRange(int priority, int ratio, string code)
    {
        // Arrange
        var tournament = WithStartingSideCuts(TournamentType.Singles);
        var before = Settings(tournament);

        // Act
        var result = tournament.SetSideCuts([new(Women.Id, priority, ratio)]);

        // Assert
        result.FirstError.Code.ShouldBe(code);
        Settings(tournament).ShouldBe(before);
    }

    [Theory(DisplayName = "StartingSideCuts should give each type its set")]
    [InlineData("Singles", "Women 1,Super Senior 2,Senior 3", TestDisplayName = "Singles")]
    [InlineData("Non-Champions", "Women 1,Super Senior 2,Senior 3", TestDisplayName = "Non-Champions")]
    [InlineData("Tournament of Champions", "Women 1,Super Senior 2,Senior 3", TestDisplayName = "Tournament of Champions")]
    [InlineData("Masters", "Women 1,Super Senior 1,Senior 1", TestDisplayName = "Masters")]
    [InlineData("Invitational", "Women 1,Super Senior 1,Senior 1", TestDisplayName = "Invitational")]
    [InlineData("Senior", "Women 1,Super Senior 2", TestDisplayName = "Senior")]
    [InlineData("Senior / Women", "Women 1,Super Senior 2", TestDisplayName = "Senior / Women")]
    [InlineData("Women", "Super Senior 1,Senior 2", TestDisplayName = "Women")]
    [InlineData("High Roller", "", TestDisplayName = "High Roller")]
    [InlineData("Over 40", "", TestDisplayName = "Over 40")]
    [InlineData("40 - 49", "", TestDisplayName = "40 - 49")]
    [InlineData("Youth", "", TestDisplayName = "Youth")]
    [InlineData("Eliminator", "", TestDisplayName = "Eliminator")]
    [InlineData("Doubles", "", TestDisplayName = "Doubles")]
    [InlineData("Trios", "", TestDisplayName = "Trios")]
    [InlineData("Baker", "", TestDisplayName = "Baker")]
    [InlineData("Over/Under 50 Doubles", "", TestDisplayName = "Over/Under 50 Doubles")]
    [InlineData("Over/Under 40 Doubles", "", TestDisplayName = "Over/Under 40 Doubles")]
    public void StartingSideCuts_ShouldGiveEachTypeItsSet(string typeName, string expected)
    {
        // Arrange
        var type = TournamentType.FromName(typeName);

        // Act
        var starting = StartingSideCuts.For(type);

        // Assert
        string.Join(',', starting.Select(s => $"{s.Name} {s.Priority}")).ShouldBe(expected);
    }

    [Fact(DisplayName = "UseStartingSideCuts should leave out a side cut that is missing or inactive")]
    public void UseStartingSideCuts_ShouldSkipMissingAndInactive()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var inactive = SideCutFactory.Create(name: StartingSideCuts.Senior, active: false);

        // Act
        tournament.UseStartingSideCuts([Women, inactive]);

        // Assert
        Settings(tournament).ShouldBe([(Women.Id, 1, 7)]);
    }

    [Fact(DisplayName = "UseStartingSideCuts should keep side cuts already set")]
    public void UseStartingSideCuts_ShouldKeepExisting()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        _ = tournament.SetSideCuts([new(Senior.Id, 1, 4)]);

        // Act
        tournament.UseStartingSideCuts(Defined);

        // Assert
        Settings(tournament).ShouldBe([(Senior.Id, 1, 4)]);
    }

    [Fact(DisplayName = "UseStartingSideCuts should do nothing once finished")]
    public void UseStartingSideCuts_ShouldSkipFinished()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Cancelled);

        // Act
        tournament.UseStartingSideCuts(Defined);

        // Assert
        tournament.SideCuts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "FollowTypeChange should bring the new type's set when staff had not changed it")]
    public void FollowTypeChange_ShouldReplace_WhenUnchangedByStaff()
    {
        // Arrange
        var tournament = WithStartingSideCuts(TournamentType.Singles);
        _ = Update(tournament, TournamentType.Women);

        // Act
        var change = tournament.FollowTypeChange(TournamentType.Singles, Defined);

        // Assert
        change.ShouldBe(SideCutTypeChange.Replaced);
        Settings(tournament).ShouldBe([(SuperSenior.Id, 1, 7), (Senior.Id, 2, 7)]);
    }

    [Fact(DisplayName = "FollowTypeChange should keep side cuts staff have changed")]
    public void FollowTypeChange_ShouldKeep_WhenStaffChanged()
    {
        // Arrange
        var tournament = WithStartingSideCuts(TournamentType.Singles);
        _ = tournament.SetSideCuts([new(Women.Id, 1, 4)]);
        _ = Update(tournament, TournamentType.Women);

        // Act
        var change = tournament.FollowTypeChange(TournamentType.Singles, Defined);

        // Assert
        change.ShouldBe(SideCutTypeChange.Unchanged);
        Settings(tournament).ShouldBe([(Women.Id, 1, 4)]);
    }

    [Theory(DisplayName = "FollowTypeChange should give a tournament with none the new set only when linked")]
    [InlineData(5, SideCutTypeChange.Replaced, TestDisplayName = "Linked")]
    [InlineData(null, SideCutTypeChange.Unchanged, TestDisplayName = "Not linked")]
    public void FollowTypeChange_ShouldDependOnLink_WhenNone(int? legacyId, SideCutTypeChange expected)
    {
        // Arrange
        var tournament = TournamentFactory.Create(tournamentType: TournamentType.Youth, legacyId: legacyId);
        _ = Update(tournament, TournamentType.Singles);

        // Act
        var change = tournament.FollowTypeChange(TournamentType.Youth, Defined);

        // Assert
        change.ShouldBe(expected);
    }

    [Theory(DisplayName = "FollowTypeChange should delete side cuts on a change to a team type")]
    [InlineData(true, SideCutTypeChange.Deleted, TestDisplayName = "Had side cuts")]
    [InlineData(false, SideCutTypeChange.Unchanged, TestDisplayName = "Had none")]
    public void FollowTypeChange_ShouldDelete_WhenTeam(bool hasSideCuts, SideCutTypeChange expected)
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        if (hasSideCuts)
        {
            _ = tournament.SetSideCuts([new(Women.Id, 1, 4)]);
        }

        _ = Update(tournament, TournamentType.Doubles);

        // Act
        var change = tournament.FollowTypeChange(TournamentType.Singles, Defined);

        // Assert
        change.ShouldBe(expected);
        tournament.SideCuts.ShouldBeEmpty();
    }

    [Theory(DisplayName = "FollowTypeChange should report nothing when the set does not change")]
    [InlineData("Singles", "Singles", TestDisplayName = "Same type")]
    [InlineData("Singles", "Non-Champions", TestDisplayName = "Same starting set")]
    public void FollowTypeChange_ShouldBeUnchanged(string from, string to)
    {
        // Arrange
        var previous = TournamentType.FromName(from);
        var tournament = WithStartingSideCuts(previous);
        _ = Update(tournament, TournamentType.FromName(to));

        // Act
        var change = tournament.FollowTypeChange(previous, Defined);

        // Assert
        change.ShouldBe(SideCutTypeChange.Unchanged);
        tournament.SideCuts.Count.ShouldBe(3);
    }

    [Fact(DisplayName = "Update should refuse a type change on a finished tournament")]
    public void Update_ShouldLockType_WhenFinished()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);

        // Act
        var error = Update(tournament, TournamentType.Women);

        // Assert
        error.ShouldBe(TournamentErrors.TournamentTypeLocked);
        tournament.TournamentType.ShouldBe(TournamentType.Singles);
    }
}