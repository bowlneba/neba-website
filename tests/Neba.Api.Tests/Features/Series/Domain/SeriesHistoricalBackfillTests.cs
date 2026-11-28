using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesHistoricalBackfillTests
{
    [Fact(DisplayName = "Advance should record the Backfill as run with nobody added when the last Qualifying tournament is historical")]
    public void Advance_ShouldRecordEmptyBackfill_WhenTournamentIsHistorical()
    {
        // Arrange
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Survivor, StageKind.Placement);
        harness.SetMembers(1, harness.Qualifiers(1).Skip(1));
        harness.Change(1, tournament => tournament with { IsHistorical = true });

        // Act
        _ = harness.Advance();

        // Assert
        harness.Series.BackfillAsOf.ShouldBe(harness.EndDate(1));
        harness.Series.FieldEntries.Count.ShouldBe(AdvancementHarness.SlotCount - 1);
        harness.Series.FieldEntries.ShouldAllBe(entry => !entry.IsBackfill);
    }

    [Fact(DisplayName = "Advance should keep stored point list entries when the last Qualifying tournament is historical")]
    public void Advance_ShouldKeepStoredBackfillEntries_WhenTournamentIsHistorical()
    {
        // Arrange
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Survivor, StageKind.Placement);
        var replacement = Neba.Api.Features.Bowlers.Domain.BowlerId.New();
        harness.SetMembers(1, harness.Qualifiers(1).Skip(1).Append(replacement));
        harness.SetBackfill(BackfillFactsFactory.Create(
            harness.EndDate(1), ready: true, points: [BowlerPointsFactFactory.Create(replacement, 100)]));
        _ = harness.Advance();
        harness.SetBackfill(null);
        harness.Change(1, tournament => tournament with { IsHistorical = true });

        // Act
        var result = harness.Advance();

        // Assert
        result.Changed.ShouldBeFalse();
        harness.Series.FieldEntries.Single(entry => entry.IsBackfill).BowlerId.ShouldBe(replacement);
    }
}
