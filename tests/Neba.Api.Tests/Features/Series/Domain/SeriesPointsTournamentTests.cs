using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesPointsTournamentTests
{
    private static readonly DateTimeOffset Later = AdvancementHarness.Now + AdvancementHarness.Grace;

    // The harness puts the Qualifying tournament on one day and the Survivor tournament a week later.
    private static DateOnly BetweenDate(AdvancementHarness harness) => harness.EndDate(1).AddDays(3);

    private static StageTournamentFacts Chosen(
        AdvancementHarness harness,
        TournamentId? id = null,
        DateOnly? endDate = null,
        TournamentStatus? status = null,
        bool statsEligible = true,
        SeasonId? seasonId = null)
        => StageTournamentFactsFactory.Create(
            tournamentId: id ?? TournamentId.New(),
            seasonId: seasonId ?? harness.Series.SeasonId,
            startDate: endDate ?? BetweenDate(harness),
            status: status ?? TournamentStatus.Completed,
            statsEligible: statsEligible);

    private static Dictionary<TournamentId, StageTournamentFacts> Facts(AdvancementHarness harness, StageTournamentFacts? chosen)
    {
        var facts = harness.Series.Stages.ToDictionary(
            stage => stage.TournamentId,
            stage => StageTournamentFactsFactory.Create(
                tournamentId: stage.TournamentId,
                seasonId: harness.Series.SeasonId,
                startDate: harness.Tournament(stage.Order).StartDate));
        if (chosen is not null)
        {
            facts[chosen.TournamentId] = chosen;
        }

        return facts;
    }

    // One vacancy (place 1 is not a member), a computed list with one bowler, then the later Stages.
    private static (AdvancementHarness Harness, BowlerId Listed) Computed(params StageKind[] later)
    {
        var listed = BowlerId.New();
        var harness = AdvancementHarness.Create([StageKind.Qualifying, .. later]);
        harness.SetMembers(1, harness.Qualifiers(1).Skip(1).Append(listed));
        harness.SetMembersOn(BetweenDate(harness), harness.Qualifiers(1).Skip(1).Append(listed));
        harness.SetBackfill(BackfillFactsFactory.Create(
            harness.EndDate(1), points: [BowlerPointsFactFactory.Create(listed, 100)]));

        return (harness.Advanced(), listed);
    }

    private static void UseChosen(AdvancementHarness harness, StageTournamentFacts chosen, bool ready, params BowlerId[] pointBowlers)
        => harness.SetBackfill(BackfillFactsFactory.Create(
            chosen.EndDate,
            ready,
            [.. pointBowlers.Select(bowler => BowlerPointsFactFactory.Create(bowler, 100))],
            chosenTournament: chosen));

    private static IEnumerable<BowlerId> ListBowlers(AdvancementHarness harness)
        => harness.Series.FieldEntries.Where(entry => entry.IsBackfill).Select(entry => entry.BowlerId);

    private static void MarkThroughList(AdvancementHarness harness)
    {
        harness.Series.MakeOfficial(harness.Stage(1).Id, harness.Series.Version, Later).IsError.ShouldBeFalse();
        harness.Series.MakePointsListOfficial(harness.Series.Version, Later).IsError.ShouldBeFalse();
    }

    [Theory(DisplayName = "A chosen points tournament should be refused when it breaks a rule")]
    [InlineData("season", "Series.PointsList.TournamentNotInSeason", TestDisplayName = "rule season, expectedCode TournamentNotInSeason")]
    [InlineData("stats", "Series.PointsList.TournamentNotStatsEligible", TestDisplayName = "rule stats, expectedCode TournamentNotStatsEligible")]
    [InlineData("cancelled", "Series.PointsList.TournamentCancelled", TestDisplayName = "rule cancelled, expectedCode TournamentCancelled")]
    [InlineData("early", "Series.PointsList.TournamentBeforeLastQualifying", TestDisplayName = "rule early, expectedCode TournamentBeforeLastQualifying")]
    [InlineData("late", "Series.PointsList.TournamentNotBeforeFinals", TestDisplayName = "rule late, expectedCode TournamentNotBeforeFinals")]
    [InlineData("missing", "Series.PointsList.TournamentNotFound", TestDisplayName = "rule missing, expectedCode TournamentNotFound")]
    public void SetPointsListTournament_ShouldRefuse_WhenTournamentBreaksARule(string rule, string expectedCode)
    {
        // Arrange
        var (harness, _) = Computed(StageKind.Survivor);
        var chosen = Chosen(
            harness,
            endDate: rule switch
            {
                "early" => harness.EndDate(1).AddDays(-1),
                "late" => harness.Tournament(2).StartDate,
                _ => null,
            },
            status: rule == "cancelled" ? TournamentStatus.Cancelled : null,
            statsEligible: rule != "stats",
            seasonId: rule == "season" ? SeasonId.New() : null);
        var facts = Facts(harness, rule == "missing" ? null : chosen);

        // Act
        var result = harness.Series.SetPointsListTournament(chosen.TournamentId, facts, OfficialReset.Refuse);

        // Assert
        result.FirstError.Code.ShouldBe(expectedCode);
        harness.Series.PointsListTournamentId.ShouldBeNull();
    }

    [Fact(DisplayName = "The points tournament should be fixed once the first Survivor Stage is Official")]
    public void SetPointsListTournament_ShouldRefuse_WhenSurvivorIsOfficial()
    {
        // Arrange
        var (harness, _) = Computed(StageKind.Survivor);
        MarkThroughList(harness);
        harness.Series.MakeOfficial(harness.Stage(2).Id, harness.Series.Version, Later).IsError.ShouldBeFalse();
        var chosen = Chosen(harness);

        // Act
        var result = harness.Series.SetPointsListTournament(chosen.TournamentId, Facts(harness, chosen), OfficialReset.Confirmed);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.PointsTournamentClosed);
        harness.Series.CanChangePointsListTournament.ShouldBeFalse();
    }

    [Fact(DisplayName = "Changing the date of an Official point list should need confirmation")]
    public void SetPointsListTournament_ShouldNeedConfirmation_WhenListIsOfficial()
    {
        // Arrange
        var (harness, _) = Computed(StageKind.Survivor);
        MarkThroughList(harness);
        var chosen = Chosen(harness);

        // Act
        var unconfirmed = harness.Series.SetPointsListTournament(chosen.TournamentId, Facts(harness, chosen), OfficialReset.Refuse);
        var confirmed = harness.Series.SetPointsListTournament(chosen.TournamentId, Facts(harness, chosen), OfficialReset.Confirmed);

        // Assert
        unconfirmed.FirstError.ShouldBe(SeriesAdvancementErrors.PointsListConfirmationRequired);
        confirmed.Value.ShouldBeTrue();
        harness.Series.PointsListTournamentId.ShouldBe(chosen.TournamentId);
    }

    [Fact(DisplayName = "A new points tournament should recalculate the list and the Computed Survivor Stage")]
    public void RecalculatePointsList_ShouldReplaceTheList()
    {
        // Arrange
        var (harness, listed) = Computed(StageKind.Survivor);
        MarkThroughList(harness);
        var other = BowlerId.New();
        var chosen = Chosen(harness);
        harness.SetMembersOn(chosen.EndDate, [other]);
        harness.Series.SetPointsListTournament(chosen.TournamentId, Facts(harness, chosen), OfficialReset.Confirmed).IsError.ShouldBeFalse();
        UseChosen(harness, chosen, ready: true, other);

        // Act
        var result = harness.Series.RecalculatePointsList(harness.Facts, Later);

        // Assert
        result.Changed.ShouldBeTrue();
        result.StatusChanged.ShouldBeTrue();
        harness.Series.PointsListStatus.ShouldBe(StageStatus.Computed);
        harness.Series.PointsListOfficialAt.ShouldBeNull();
        harness.Series.BackfillAsOf.ShouldBe(chosen.EndDate);
        ListBowlers(harness).ShouldBe([other]);
        harness.Stage(2).SurvivorOutcomes.Select(o => o.BowlerId).ShouldContain(other);
        harness.Stage(2).SurvivorOutcomes.Select(o => o.BowlerId).ShouldNotContain(listed);
    }

    [Fact(DisplayName = "A new points tournament without results should leave the list Pending and the Survivor Stage Stale")]
    public void RecalculatePointsList_ShouldLeaveListPending_WhenNotReady()
    {
        // Arrange
        var (harness, _) = Computed(StageKind.Survivor);
        var outcomes = harness.Stage(2).SurvivorOutcomes.Count;
        var chosen = Chosen(harness);
        harness.Series.SetPointsListTournament(chosen.TournamentId, Facts(harness, chosen), OfficialReset.Refuse).IsError.ShouldBeFalse();
        UseChosen(harness, chosen, ready: false);

        // Act
        _ = harness.Series.RecalculatePointsList(harness.Facts, Later);

        // Assert
        harness.Series.PointsListStatus.ShouldBe(StageStatus.Pending);
        harness.Series.PointsListComputedAt.ShouldBeNull();
        harness.Series.BackfillAsOf.ShouldBeNull();
        ListBowlers(harness).ShouldBeEmpty();
        harness.Stage(2).IsStale.ShouldBeTrue();
        harness.Stage(2).SurvivorOutcomes.Count.ShouldBe(outcomes);
    }

    [Fact(DisplayName = "Results for the chosen tournament should compute the list even though it is not a Stage")]
    public void Advance_ShouldComputeTheList_ForThePointsTournament()
    {
        // Arrange
        var (harness, listed) = Computed(StageKind.Survivor);
        var chosen = Chosen(harness);
        harness.Series.SetPointsListTournament(chosen.TournamentId, Facts(harness, chosen), OfficialReset.Refuse).IsError.ShouldBeFalse();
        UseChosen(harness, chosen, ready: false);
        _ = harness.Series.RecalculatePointsList(harness.Facts, Later);
        UseChosen(harness, chosen, ready: true, listed);

        // Act
        var result = harness.Series.Advance(chosen.TournamentId, harness.Facts, Later);

        // Assert
        result.Changed.ShouldBeTrue();
        harness.Series.PointsListStatus.ShouldBe(StageStatus.Computed);
        ListBowlers(harness).ShouldBe([listed]);
        harness.Stage(2).IsStale.ShouldBeFalse();
    }

    [Fact(DisplayName = "A chosen tournament that stops being valid should leave the list Stale with its bowlers")]
    public void Advance_ShouldMarkTheListStale_WhenChosenTournamentIsCancelled()
    {
        // Arrange
        var (harness, listed) = Computed(StageKind.Survivor);
        var chosen = Chosen(harness);
        harness.Series.SetPointsListTournament(chosen.TournamentId, Facts(harness, chosen), OfficialReset.Refuse).IsError.ShouldBeFalse();
        UseChosen(harness, chosen, ready: true, listed);
        _ = harness.Series.RecalculatePointsList(harness.Facts, Later);
        UseChosen(harness, chosen with { Status = TournamentStatus.Cancelled }, ready: true, listed);

        // Act
        _ = harness.Series.Advance(chosen.TournamentId, harness.Facts, Later);

        // Assert
        harness.Series.PointsListStatus.ShouldBe(StageStatus.Computed);
        harness.Series.PointsListIsStale.ShouldBeTrue();
        ListBowlers(harness).ShouldBe([listed]);
    }

    private static AdvancementHarness AllOfficial()
    {
        var (harness, _) = Computed(StageKind.Survivor, StageKind.Placement);
        MarkThroughList(harness);
        harness.Series.MakeOfficial(harness.Stage(2).Id, harness.Series.Version, Later).IsError.ShouldBeFalse();
        harness.Series.SetPrizeFund(
            [.. Enumerable.Range(1, 6).Select(p => SeriesPrizeDefinitionFactory.Create(p, 100m))],
            harness.Series.Version).IsError.ShouldBeFalse();
        harness.Series.MakeOfficial(harness.Stage(3).Id, harness.Series.Version, Later).IsError.ShouldBeFalse();
        harness.Series.Payouts.ShouldNotBeEmpty();

        return harness;
    }

    [Fact(DisplayName = "A confirmed Recompute of the point list should reset Official later Stages and clear Placement payouts")]
    public void RecomputePointsList_ShouldResetLaterStages_WhenConfirmed()
    {
        // Arrange
        var harness = AllOfficial();

        // Act
        var unconfirmed = harness.Series.RecomputePointsList(OfficialReset.Refuse, harness.Series.Version, harness.Facts, Later);
        var confirmed = harness.Series.RecomputePointsList(OfficialReset.Confirmed, harness.Series.Version, harness.Facts, Later);

        // Assert
        unconfirmed.FirstError.Code.ShouldBe("Series.Recompute.ConfirmationRequired");
        ((int[])unconfirmed.FirstError.Metadata![SeriesAdvancementErrors.OfficialStageOrdersKey]).ShouldBe([2, 3]);
        confirmed.IsError.ShouldBeFalse();
        confirmed.Value.PayoutsClearedCount.ShouldBeGreaterThan(0);
        harness.Series.PointsListStatus.ShouldBe(StageStatus.Computed);
        harness.Stage(1).Status.ShouldBe(StageStatus.Official);
        harness.Stage(2).Status.ShouldBe(StageStatus.Computed);
        harness.Stage(3).Status.ShouldBe(StageStatus.Computed);
        harness.Series.Payouts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A confirmed Recompute should reset an Official Stage that can no longer compute, keeping its rows as Stale")]
    public void RecomputePointsList_ShouldKeepRowsStale_WhenAStageCannotCompute()
    {
        // Arrange
        var harness = AllOfficial();
        var outcomes = harness.Stage(2).SurvivorOutcomes.Count;
        harness.SetSquads(2, []);

        // Act
        var result = harness.Series.RecomputePointsList(OfficialReset.Confirmed, harness.Series.Version, harness.Facts, Later);

        // Assert
        result.IsError.ShouldBeFalse();
        harness.Stage(2).Status.ShouldBe(StageStatus.Computed);
        harness.Stage(2).IsStale.ShouldBeTrue();
        harness.Stage(2).SurvivorOutcomes.Count.ShouldBe(outcomes);
    }
}