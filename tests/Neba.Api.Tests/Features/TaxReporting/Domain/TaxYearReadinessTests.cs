using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxYearReadinessTests
{
    [Fact(DisplayName = "Evaluate should be ready when no check fails")]
    public void Evaluate_ShouldBeReady_WhenNoCheckFails()
    {
        // Arrange
        var facts = TaxYearReadinessFactsFactory.Create();

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        readiness.IsReady.ShouldBeTrue();
        readiness.Checks.ShouldBeEmpty();
        readiness.Year.ShouldBe(facts.Year);
    }

    [Fact(DisplayName = "Evaluate should stay ready when the only checks are warnings")]
    public void Evaluate_ShouldStayReady_WhenOnlyWarnings()
    {
        // Arrange
        var facts = TaxYearReadinessFactsFactory.Create(series: [SeriesPayoutFactsFactory.Create(placementStale: true)]);

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        readiness.IsReady.ShouldBeTrue();
        readiness.Checks.ShouldHaveSingleItem().Kind.ShouldBe(ReadinessCheckKind.SeriesPlacementStale);
    }

    [Fact(DisplayName = "Evaluate should not be ready and should report NoThreshold when the year has no threshold")]
    public void Evaluate_ShouldReportNoThreshold_WhenYearHasNoThreshold()
    {
        // Arrange
        var facts = TaxYearReadinessFactsFactory.Create(hasThreshold: false);

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        readiness.IsReady.ShouldBeFalse();
        var check = readiness.Checks.ShouldHaveSingleItem();
        check.Kind.ShouldBe(ReadinessCheckKind.NoThreshold);
        check.SubjectId.ShouldBeNull();
    }

    [Fact(DisplayName = "Evaluate should report TournamentNotFinished for a Scheduled tournament ending in the year")]
    public void Evaluate_ShouldReportTournamentNotFinished_WhenScheduled()
    {
        // Arrange
        var tournament = ReadinessTournamentFactsFactory.Create(status: TournamentStatus.Scheduled, resultsRecorded: false);
        var facts = TaxYearReadinessFactsFactory.Create(tournaments: [tournament]);

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        readiness.IsReady.ShouldBeFalse();
        var check = readiness.Checks.ShouldHaveSingleItem();
        check.Kind.ShouldBe(ReadinessCheckKind.TournamentNotFinished);
        check.SubjectId.ShouldBe(tournament.Id.Value.ToString());
        check.SubjectName.ShouldBe(tournament.Name);
        check.Details.ShouldHaveSingleItem().Date.ShouldBe(tournament.EndDate);
    }

    [Fact(DisplayName = "Evaluate should report ResultsNotRecorded for a finished tournament with no ResultsRecordedAt")]
    public void Evaluate_ShouldReportResultsNotRecorded_WhenFinishedWithoutResults()
    {
        // Arrange
        var facts = TaxYearReadinessFactsFactory.Create(tournaments:
        [
            ReadinessTournamentFactsFactory.Create(status: TournamentStatus.Completed, resultsRecorded: false),
            ReadinessTournamentFactsFactory.Create(status: TournamentStatus.Truncated, resultsRecorded: false)
        ]);

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        readiness.Checks.Count.ShouldBe(2);
        readiness.Checks.ShouldAllBe(check => check.Kind == ReadinessCheckKind.ResultsNotRecorded);
    }

    [Fact(DisplayName = "Evaluate should ignore Cancelled tournaments")]
    public void Evaluate_ShouldIgnoreCancelledTournaments()
    {
        // Arrange
        var facts = TaxYearReadinessFactsFactory.Create(
            tournaments: [ReadinessTournamentFactsFactory.Create(status: TournamentStatus.Cancelled, resultsRecorded: false)]);

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        readiness.IsReady.ShouldBeTrue();
        readiness.Checks.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Evaluate should report one SkippedResultRows check per tournament with a detail row per skipped bowler")]
    public void Evaluate_ShouldReportOneSkippedCheckPerTournament()
    {
        // Arrange
        var first = ReadinessTournamentFactsFactory.Create(name: "Alpha Open");
        var second = ReadinessTournamentFactsFactory.Create(name: "Beta Open");
        var facts = TaxYearReadinessFactsFactory.Create(
            tournaments: [first, second],
            skippedResults:
            [
                SkippedResultFactsFactory.Create(first.Id, first.Name, legacyBowlerId: 200_002),
                SkippedResultFactsFactory.Create(first.Id, first.Name, legacyBowlerId: 200_001),
                SkippedResultFactsFactory.Create(second.Id, second.Name, legacyBowlerId: 200_003)
            ]);

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        readiness.IsReady.ShouldBeFalse();
        readiness.Checks.Count.ShouldBe(2);
        readiness.Checks.ShouldAllBe(check => check.Kind == ReadinessCheckKind.SkippedResultRows);
        readiness.Checks[0].SubjectName.ShouldBe("Alpha Open");
        readiness.Checks[0].Details.Select(d => d.LegacyBowlerId).ShouldBe([200_001, 200_002]);
        readiness.Checks[1].Details.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "Evaluate should put a skipped row's Software prize money in the detail's Amount and name its linked bowler, if any")]
    public void Evaluate_ShouldCarryAmountAndLinkedBowlerInDetail()
    {
        // Arrange
        var tournament = ReadinessTournamentFactsFactory.Create();
        var linked = LinkedBowlerFactory.Create();
        var facts = TaxYearReadinessFactsFactory.Create(
            tournaments: [tournament],
            skippedResults:
            [
                SkippedResultFactsFactory.Create(
                    tournament.Id, tournament.Name, legacyBowlerId: 200_001, bowler: linked,
                    reason: SkippedResultReason.DuplicateRows, rowCount: 2, softwarePrizeMoney: 410.25m),
                SkippedResultFactsFactory.Create(tournament.Id, tournament.Name, legacyBowlerId: 200_002, softwarePrizeMoney: 99m)
            ]);

        // Act
        var details = TaxYearReadiness.Evaluate(facts).Checks.Single().Details.ToList();

        // Assert
        details[0].Amount.ShouldBe(410.25m);
        details[0].BowlerId.ShouldBe(linked.BowlerId);
        details[0].BowlerName.ShouldBe(linked.ListName);
        details[0].Reason.ShouldBe(SkippedResultReason.DuplicateRows);
        details[0].RowCount.ShouldBe(2);
        details[1].Amount.ShouldBe(99m);
        details[1].BowlerId.ShouldBeNull();
        details[1].BowlerName.ShouldBeNull();
    }

    [Fact(DisplayName = "Evaluate should run SeriesPayoutSettlement.Check for each Series")]
    public void Evaluate_ShouldCheckEachSeries()
    {
        // Arrange
        var unsettled = SeriesPayoutFactsFactory.Create(seriesName: "Unsettled", placementOfficial: false);
        var settled = SeriesPayoutFactsFactory.Create(seriesName: "Settled");
        var facts = TaxYearReadinessFactsFactory.Create(series: [settled, unsettled]);

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        var check = readiness.Checks.ShouldHaveSingleItem();
        check.Kind.ShouldBe(ReadinessCheckKind.SeriesPayoutNotSettled);
        check.SubjectName.ShouldBe("Unsettled");
        check.Details.ShouldHaveSingleItem().Step.ShouldBe(PayoutStep.Placement);
    }

    [Fact(DisplayName = "Evaluate should sort checks by kind and keep each kind's order")]
    public void Evaluate_ShouldSortChecksByKind()
    {
        // Arrange
        var late = ReadinessTournamentFactsFactory.Create(name: "Zulu", endDate: new DateOnly(2026, 9, 1), status: TournamentStatus.Scheduled, resultsRecorded: false);
        var early = ReadinessTournamentFactsFactory.Create(name: "Alpha", endDate: new DateOnly(2026, 3, 1), status: TournamentStatus.Scheduled, resultsRecorded: false);
        var noResults = ReadinessTournamentFactsFactory.Create(name: "Mike", status: TournamentStatus.Completed, resultsRecorded: false);
        var facts = TaxYearReadinessFactsFactory.Create(
            hasThreshold: false,
            tournaments: [late, noResults, early],
            skippedResults: [SkippedResultFactsFactory.Create(noResults.Id, noResults.Name)]);

        // Act
        var checks = TaxYearReadiness.Evaluate(facts).Checks;

        // Assert
        checks.Select(c => c.Kind.Name).ShouldBe(
        [
            ReadinessCheckKind.NoThreshold.Name,
            ReadinessCheckKind.TournamentNotFinished.Name,
            ReadinessCheckKind.TournamentNotFinished.Name,
            ReadinessCheckKind.ResultsNotRecorded.Name,
            ReadinessCheckKind.SkippedResultRows.Name
        ]);
        checks.Where(c => c.Kind == ReadinessCheckKind.TournamentNotFinished).Select(c => c.SubjectName).ShouldBe(["Alpha", "Zulu"]);
    }

    [Theory(DisplayName = "Evaluate should name one failing check per kind")]
    [InlineData("noThreshold", TestDisplayName = "No threshold")]
    [InlineData("tournamentNotFinished", TestDisplayName = "Tournament not finished")]
    [InlineData("resultsNotRecorded", TestDisplayName = "Results not recorded")]
    [InlineData("seriesWithoutPlacement", TestDisplayName = "Series without Placement")]
    [InlineData("seriesPayoutNotSettled", TestDisplayName = "Series payout not settled")]
    [InlineData("skippedResultRows", TestDisplayName = "Skipped result rows")]
    public void Evaluate_ShouldNameOneFailingCheckPerKind(string kindName)
    {
        // Arrange
        var tournament = ReadinessTournamentFactsFactory.Create();
        var facts = kindName switch
        {
            "noThreshold" => TaxYearReadinessFactsFactory.Create(hasThreshold: false),
            "tournamentNotFinished" => TaxYearReadinessFactsFactory.Create(tournaments: [ReadinessTournamentFactsFactory.Create(status: TournamentStatus.Scheduled, resultsRecorded: false)]),
            "resultsNotRecorded" => TaxYearReadinessFactsFactory.Create(tournaments: [ReadinessTournamentFactsFactory.Create(resultsRecorded: false)]),
            "seriesWithoutPlacement" => TaxYearReadinessFactsFactory.Create(series: [SeriesPayoutFactsFactory.Create(hasPlacementStage: false, finaleDate: new DateOnly(2026, 11, 7))]),
            "seriesPayoutNotSettled" => TaxYearReadinessFactsFactory.Create(series: [SeriesPayoutFactsFactory.Create(placementOfficial: false)]),
            _ => TaxYearReadinessFactsFactory.Create(tournaments: [tournament], skippedResults: [SkippedResultFactsFactory.Create(tournament.Id, tournament.Name)])
        };

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        readiness.IsReady.ShouldBeFalse();
        readiness.Checks.ShouldHaveSingleItem().Kind.ShouldBe(ReadinessCheckKind.FromName(kindName));
    }

    [Fact(DisplayName = "Evaluate should warn about unverified bowlers by name, and stay ready")]
    public void Evaluate_ShouldWarnAboutUnverifiedBowlers()
    {
        // Arrange
        var facts = TaxYearReadinessFactsFactory.Create(unverifiedBowlers:
            [new LinkedBowler(BowlerId.New(), "Zed, Ann"), new LinkedBowler(BowlerId.New(), "Ames, Bo")]);

        // Act
        var readiness = TaxYearReadiness.Evaluate(facts);

        // Assert
        readiness.IsReady.ShouldBeTrue();
        var check = readiness.Checks.ShouldHaveSingleItem();
        check.Kind.ShouldBe(ReadinessCheckKind.TinNotVerified);
        check.Details.Select(detail => detail.BowlerName).ShouldBe(["Ames, Bo", "Zed, Ann"]);
    }
}
