using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesPointsListTests
{
    private static readonly DateTimeOffset Now = AdvancementHarness.Now;

    private const string Reason = "From the printed point list.";

    // One Qualifying Stage whose place 1 bowler is not a member (one vacancy), then a Survivor Stage.
    private static AdvancementHarness OneVacancy(params BowlerId[] pointBowlers)
    {
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Survivor);
        harness.SetMembers(1, harness.Qualifiers(1).Skip(1).Concat(pointBowlers));
        harness.SetBackfill(BackfillFactsFactory.Create(
            harness.EndDate(1),
            ready: true,
            points: [.. pointBowlers.Select((bowler, index) => BowlerPointsFactFactory.Create(bowler, 100 - index))]));

        return harness;
    }

    private static IEnumerable<BowlerId> ListBowlers(AdvancementHarness harness)
        => harness.Series.FieldEntries.Where(entry => entry.IsBackfill).Select(entry => entry.BowlerId);

    [Fact(DisplayName = "The last Qualifying Stage should be made Official without waiting for the point list")]
    public void MakeOfficial_ShouldNotWaitForThePointsList_ForTheLastQualifyingStage()
    {
        // Arrange
        var harness = OneVacancy();
        harness.SetBackfill(BackfillFactsFactory.Create(harness.EndDate(1), ready: false, points: []));
        _ = harness.Advance();

        // Act
        var result = harness.Series.MakeOfficial(harness.Stage(1).Id, harness.Series.Version, Now);

        // Assert
        result.IsError.ShouldBeFalse();
        harness.Series.PointsListStatus.ShouldBe(StageStatus.Pending);
        harness.Stage(2).Status.ShouldBe(StageStatus.Pending);
    }

    [Fact(DisplayName = "A Survivor Stage should not be made Official until the point list is")]
    public void MakeOfficial_ShouldBlockSurvivor_UntilPointsListIsOfficial()
    {
        // Arrange
        var harness = OneVacancy(BowlerId.New()).Advanced();
        harness.Series.MakeOfficial(harness.Stage(1).Id, harness.Series.Version, Now).IsError.ShouldBeFalse();

        // Act
        var blocked = harness.Series.MakeOfficialBlocker(harness.Stage(2));
        var marked = harness.Series.MakePointsListOfficial(harness.Series.Version, Now);
        var after = harness.Series.MakeOfficialBlocker(harness.Stage(2));

        // Assert
        blocked.ShouldBe(SeriesAdvancementErrors.OfficialAwaitingPointsList);
        marked.IsError.ShouldBeFalse();
        after.ShouldBeNull();
        harness.Series.PointsListOfficialAt.ShouldBe(Now);
    }

    [Fact(DisplayName = "MakePointsListOfficial should wait for every Qualifying Stage to be Official")]
    public void MakePointsListOfficial_ShouldReturnConflict_WhenQualifyingIsNotOfficial()
    {
        // Arrange
        var harness = OneVacancy(BowlerId.New()).Advanced();

        // Act
        var result = harness.Series.MakePointsListOfficial(harness.Series.Version, Now);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.OfficialEarlierStageNotOfficial(1));
    }

    [Fact(DisplayName = "An added bowler should take a vacancy and survive a recompute")]
    public void AddToPointsList_ShouldTakeAVacancy()
    {
        // Arrange
        var best = BowlerId.New();
        var picked = BowlerId.New();
        var harness = OneVacancy(best).Advanced();

        // Act
        var result = harness.Series.AddToPointsList(
            picked, 40, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);
        _ = harness.Advance(now: Now.AddHours(1));

        // Assert
        result.IsError.ShouldBeFalse();
        ListBowlers(harness).ShouldBe([picked]);
        var entry = harness.Series.FieldEntries.Single(e => e.IsBackfill);
        entry.BackfillPoints.ShouldBe(40);
        entry.ViaOverride.ShouldBeTrue();
    }

    [Fact(DisplayName = "Staff should be able to add more bowlers than there are vacancies")]
    public void AddToPointsList_ShouldAllowMoreThanTheVacancies()
    {
        // Arrange
        var harness = OneVacancy().Advanced();
        var first = BowlerId.New();
        var second = BowlerId.New();

        // Act
        harness.Series.AddToPointsList(first, 40, Reason, "admin-1", harness.Series.Version, harness.Facts, Now).IsError.ShouldBeFalse();
        harness.Series.AddToPointsList(second, 40, Reason, "admin-1", harness.Series.Version, harness.Facts, Now).IsError.ShouldBeFalse();

        // Assert
        ListBowlers(harness).ShouldBe([first, second], ignoreOrder: true);
    }

    [Fact(DisplayName = "Clearing a bowler should give the spot to the next bowler in points")]
    public void ClearFromPointsList_ShouldAdvanceTheNextBowler()
    {
        // Arrange
        var best = BowlerId.New();
        var next = BowlerId.New();
        var harness = OneVacancy(best, next).Advanced();

        // Act
        var result = harness.Series.ClearFromPointsList(best, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);

        // Assert
        result.IsError.ShouldBeFalse();
        ListBowlers(harness).ShouldBe([next]);
    }

    [Fact(DisplayName = "A pre-2026 point list should compute with nobody added, ready for manual picks")]
    public void Advance_ShouldComputeAnEmptyList_WhenPointsDateIsHistorical()
    {
        // Arrange
        var harness = OneVacancy(BowlerId.New());
        harness.SetBackfill(BackfillFactsFactory.Create(harness.EndDate(1), ready: false, points: []) with { IsHistorical = true });

        // Act
        _ = harness.Advance();

        // Assert
        harness.Series.PointsListStatus.ShouldBe(StageStatus.Computed);
        harness.Series.BackfillAsOf.ShouldBe(harness.EndDate(1));
        ListBowlers(harness).ShouldBeEmpty();
    }

    [Fact(DisplayName = "The point list should use the date of the chosen tournament")]
    public void Advance_ShouldUseTheChosenDate()
    {
        // Arrange
        var bowler = BowlerId.New();
        var harness = OneVacancy(bowler);
        var later = harness.EndDate(1).AddDays(60);
        harness.SetBackfill(BackfillFactsFactory.Create(later, ready: true, points: [BowlerPointsFactFactory.Create(bowler, 10)]));
        harness.SetMembersOn(later, [bowler]);

        // Act
        _ = harness.Advance();

        // Assert
        harness.Series.BackfillAsOf.ShouldBe(later);
        ListBowlers(harness).ShouldBe([bowler]);
    }

    [Fact(DisplayName = "A Recompute that reaches an Official point list should ask for confirmation")]
    public void RecomputePointsList_ShouldAskForConfirmation_WhenOfficial()
    {
        // Arrange
        var harness = OneVacancy(BowlerId.New()).Advanced();
        harness.Series.MakeOfficial(harness.Stage(1).Id, harness.Series.Version, Now).IsError.ShouldBeFalse();
        harness.Series.MakePointsListOfficial(harness.Series.Version, Now).IsError.ShouldBeFalse();

        // Act
        var unconfirmed = harness.Series.RecomputePointsList(OfficialReset.Refuse, harness.Series.Version, harness.Facts, Now);
        var confirmed = harness.Series.RecomputePointsList(OfficialReset.Confirmed, harness.Series.Version, harness.Facts, Now);

        // Assert
        unconfirmed.FirstError.Code.ShouldBe("Series.Recompute.ConfirmationRequired");
        unconfirmed.FirstError.Description.ShouldStartWith("The point list is official.");
        confirmed.IsError.ShouldBeFalse();
        harness.Series.PointsListStatus.ShouldBe(StageStatus.Computed);
    }

    // A list that can no longer be rebuilt: its chosen tournament stopped counting toward stats.
    private static void BreakPointsTournament(AdvancementHarness harness)
        => harness.SetBackfill(BackfillFactsFactory.Create(
            harness.EndDate(1),
            ready: true,
            points: [],
            chosenTournament: StageTournamentFactsFactory.Create(
                seasonId: harness.Series.SeasonId, startDate: harness.EndDate(1), statsEligible: false)));

    [Fact(DisplayName = "Adding to a point list that cannot be rebuilt should be refused and change nothing")]
    public void AddToPointsList_ShouldRefuse_WhenTheListCannotBeRebuilt()
    {
        // Arrange
        var harness = OneVacancy(BowlerId.New()).Advanced();
        BreakPointsTournament(harness);
        var version = harness.Series.Version;

        // Act
        var result = harness.Series.AddToPointsList(
            BowlerId.New(), 40, Reason, "admin-1", version, harness.Facts, Now);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.PointsListCannotRebuild);
        harness.Series.PointsListOverrides.ShouldBeEmpty();
        harness.Series.Version.ShouldBe(version);
    }

    [Fact(DisplayName = "Clearing from a point list that cannot be rebuilt should be refused and change nothing")]
    public void ClearFromPointsList_ShouldRefuse_WhenTheListCannotBeRebuilt()
    {
        // Arrange
        var best = BowlerId.New();
        var harness = OneVacancy(best).Advanced();
        harness.SetBackfill(BackfillFactsFactory.Create(harness.EndDate(1), ready: false, points: []));

        // Act
        var result = harness.Series.ClearFromPointsList(best, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.PointsListCannotRebuild);
        harness.Series.PointsListOverrides.ShouldBeEmpty();
        ListBowlers(harness).ShouldBe([best]);
    }

    [Fact(DisplayName = "Removing an override from a point list that cannot be rebuilt should be refused and keep it")]
    public void RemovePointsListOverride_ShouldRefuse_WhenTheListCannotBeRebuilt()
    {
        // Arrange
        var harness = OneVacancy().Advanced();
        var picked = BowlerId.New();
        var added = harness.Series.AddToPointsList(picked, 40, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);
        harness.SetBackfill(BackfillFactsFactory.Create(harness.EndDate(1), ready: false, points: []));

        // Act
        var result = harness.Series.RemovePointsListOverride(
            added.Value.PointsListOverrideId!.Value, harness.Series.Version, harness.Facts, Now);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.PointsListCannotRebuild);
        harness.Series.PointsListOverrides.Count.ShouldBe(1);
        ListBowlers(harness).ShouldBe([picked]);
    }

    [Fact(DisplayName = "An add that fills the last vacancy should be allowed while the points are not ready")]
    public void AddToPointsList_ShouldSucceed_WhenTheAddLeavesNoVacancy()
    {
        // Arrange
        var harness = OneVacancy().Advanced();
        harness.SetBackfill(BackfillFactsFactory.Create(harness.EndDate(1), ready: false, points: []));
        var picked = BowlerId.New();

        // Act
        var result = harness.Series.AddToPointsList(picked, 40, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);

        // Assert
        result.IsError.ShouldBeFalse();
        ListBowlers(harness).ShouldBe([picked]);
    }

#nullable disable
    [Theory(DisplayName = "A point list pick should need a reason")]
    [InlineData(null, TestDisplayName = "null")]
    [InlineData("   ", TestDisplayName = "blank")]
    public void AddToPointsList_ShouldRefuse_WithoutAReason(string reason)
    {
        // Arrange
        var harness = OneVacancy().Advanced();

        // Act
        var result = harness.Series.AddToPointsList(
            BowlerId.New(), 40, reason, "admin-1", harness.Series.Version, harness.Facts, Now);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.OverrideReasonRequired);
        harness.Series.PointsListOverrides.ShouldBeEmpty();
    }
#nullable enable

    [Fact(DisplayName = "A point list pick should refuse a reason that is too long")]
    public void AddToPointsList_ShouldRefuse_AReasonThatIsTooLong()
    {
        // Arrange
        var harness = OneVacancy().Advanced();
        var reason = new string('x', StageOverride.ReasonMaxLength + 1);

        // Act
        var result = harness.Series.AddToPointsList(
            BowlerId.New(), 40, reason, "admin-1", harness.Series.Version, harness.Facts, Now);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.OverrideReasonTooLong(StageOverride.ReasonMaxLength));
    }

    [Fact(DisplayName = "Adding or clearing a bowler who already has a point list pick should be refused")]
    public void PointsListPicks_ShouldRefuse_ASecondPickForOneBowler()
    {
        // Arrange
        var best = BowlerId.New();
        var harness = OneVacancy(best).Advanced();
        harness.Series.ClearFromPointsList(best, Reason, "admin-1", harness.Series.Version, harness.Facts, Now)
            .IsError.ShouldBeFalse();

        // Act
        var added = harness.Series.AddToPointsList(best, 40, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);
        var cleared = harness.Series.ClearFromPointsList(best, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);

        // Assert
        added.FirstError.ShouldBe(SeriesAdvancementErrors.PointsListOverrideExists);
        cleared.FirstError.ShouldBe(SeriesAdvancementErrors.PointsListOverrideExists);
    }

    [Fact(DisplayName = "Clearing a bowler who is not on the point list should be refused")]
    public void ClearFromPointsList_ShouldRefuse_ABowlerNotOnTheList()
    {
        // Arrange
        var harness = OneVacancy(BowlerId.New()).Advanced();

        // Act
        var result = harness.Series.ClearFromPointsList(
            BowlerId.New(), Reason, "admin-1", harness.Series.Version, harness.Facts, Now);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.BowlerNotOnPointsList);
    }

    [Fact(DisplayName = "A point list pick should be refused for a stale Version")]
    public void ClearFromPointsList_ShouldRefuse_AStaleVersion()
    {
        // Arrange
        var best = BowlerId.New();
        var harness = OneVacancy(best).Advanced();

        // Act
        var result = harness.Series.ClearFromPointsList(
            best, Reason, "admin-1", harness.Series.Version - 1, harness.Facts, Now);

        // Assert
        result.IsError.ShouldBeTrue();
        harness.Series.PointsListOverrides.ShouldBeEmpty();
    }

    [Fact(DisplayName = "An Official point list should refuse to add, clear or remove a pick")]
    public void PointsListPicks_ShouldRefuse_AnOfficialList()
    {
        // Arrange
        var best = BowlerId.New();
        var harness = OneVacancy().Advanced();
        var added = harness.Series.AddToPointsList(best, 40, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);
        harness.Series.MakeOfficial(harness.Stage(1).Id, harness.Series.Version, Now).IsError.ShouldBeFalse();
        harness.Series.MakePointsListOfficial(harness.Series.Version, Now).IsError.ShouldBeFalse();
        var expected = SeriesAdvancementErrors.PointsListNotEditable(StageStatus.Official);

        // Act
        var another = harness.Series.AddToPointsList(
            BowlerId.New(), 40, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);
        var removed = harness.Series.RemovePointsListOverride(
            added.Value.PointsListOverrideId!.Value, harness.Series.Version, harness.Facts, Now);

        // Assert
        another.FirstError.Description.ShouldBe(expected.Description);
        removed.FirstError.Description.ShouldBe(expected.Description);
        harness.Series.PointsListOverrides.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A point list that is not computed yet should say so when a pick is added")]
    public void AddToPointsList_ShouldRefuse_APendingList()
    {
        // Arrange
        var harness = OneVacancy();

        // Act
        var result = harness.Series.AddToPointsList(
            BowlerId.New(), 40, Reason, "admin-1", harness.Series.Version, harness.Facts, Now);

        // Assert
        result.FirstError.Description.ShouldBe(SeriesAdvancementErrors.PointsListNotEditable(StageStatus.Pending).Description);
    }

    [Fact(DisplayName = "A Series with no Qualifying tournament should have no point list to recompute or date")]
    public void PointsList_ShouldNotExist_WithoutAQualifyingTournament()
    {
        // Arrange
        var harness = AdvancementHarness.Create(StageKind.Placement);
        var chosen = StageTournamentFactsFactory.Create(seasonId: harness.Series.SeasonId);

        // Act
        var recomputed = harness.Series.RecomputePointsList(
            OfficialReset.Refuse, harness.Series.Version, harness.Facts, Now);
        var dated = harness.Series.SetPointsListTournament(
            chosen.TournamentId,
            new Dictionary<TournamentId, StageTournamentFacts> { [chosen.TournamentId] = chosen },
            OfficialReset.Refuse);

        // Assert
        recomputed.FirstError.ShouldBe(SeriesAdvancementErrors.NoPointsList);
        dated.FirstError.Code.ShouldBe(SeriesAdvancementErrors.PointsTournamentNeedsQualifying.Code);
    }

    [Fact(DisplayName = "Recomputing an Official list that cannot be rebuilt should return it to Computed and mark it stale")]
    public void RecomputePointsList_ShouldResetAndMarkStale_WhenTheListCannotBeRebuilt()
    {
        // Arrange
        var best = BowlerId.New();
        var harness = OneVacancy(best).Advanced();
        harness.Series.MakeOfficial(harness.Stage(1).Id, harness.Series.Version, Now).IsError.ShouldBeFalse();
        harness.Series.MakePointsListOfficial(harness.Series.Version, Now).IsError.ShouldBeFalse();
        BreakPointsTournament(harness);

        // Act
        var result = harness.Series.RecomputePointsList(
            OfficialReset.Confirmed, harness.Series.Version, harness.Facts, Now);

        // Assert
        result.IsError.ShouldBeFalse();
        harness.Series.PointsListStatus.ShouldBe(StageStatus.Computed);
        harness.Series.PointsListIsStale.ShouldBeTrue();
        ListBowlers(harness).ShouldBe([best]);
    }
}