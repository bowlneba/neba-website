using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

/// <summary>
/// A Qualifying and a Placement Stage over eight bowlers with a four-bowler Finale, and a prize amount of 100 times the
/// position for each of the eight positions.
/// </summary>
internal static class FinaleHarness
{
    public const int FinalistCount = 4;

    private static readonly DateTimeOffset Later = AdvancementHarness.Now + AdvancementHarness.Grace;

    /// <summary>Both Stages Computed.</summary>
    public static AdvancementHarness Computed(int finalistCount = FinalistCount)
    {
        var harness = AdvancementHarness.CreateWithFinale(
            SeriesFinaleDefinitionFactory.Create(finalistCount: finalistCount, date: new DateOnly(2025, 12, 1)),
            StageKind.Qualifying,
            StageKind.Placement).Advanced();

        harness.Series.SetPrizeFund(
            [.. Enumerable.Range(1, AdvancementHarness.SlotCount).Select(p => SeriesPrizeDefinitionFactory.Create(p, 100m * p))],
            harness.Series.Version).IsError.ShouldBeFalse();

        return harness;
    }

    /// <summary>Both Stages Official, so positions 5 to 8 are paid.</summary>
    public static AdvancementHarness PlacementPaid(int finalistCount = FinalistCount)
    {
        var harness = Computed(finalistCount);
        _ = harness.Series.MakeReadyStagesOfficial(Later);

        return harness;
    }
}
