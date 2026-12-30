using System.Text.Json;

using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain.FinalsCuts;

/// <summary>Worked examples 1 to 3, on the scores of the July 2026 Singles.</summary>
[UnitTest]
[Component("Tournaments")]
public sealed class FinalsCutJuly2026Tests
{
    private const decimal SquadCutRatio = 6m;
    private const int SideCutRatio = 7;
    private const int SideCutEntries = 28;

    private static readonly FinalsCutRules Rules2026 = new(FinalsFieldMethod.Steps, FinalsSideCutMethod.TakeAtLargeSpots, 0);
    private static readonly FinalsCutRules Rules2027 = new(FinalsFieldMethod.RoundedDown, FinalsSideCutMethod.AddSpots, 0);

    private static readonly int[] TopSideCutTotals = [1098, 1055, 1041, 1040];

    private static readonly IReadOnlyList<List<(int Bowler, int Total)>> Squads = Load();

    private static List<List<(int Bowler, int Total)>> Load()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Features", "Tournaments", "Samples", "2026-07-Singles.json")));

        return
        [
            .. document.RootElement.GetProperty("Squads").EnumerateArray().Select(squad => squad
                .GetProperty("SquadScores").EnumerateArray()
                .Select(bowler => (
                    bowler.GetProperty("BowlerId").GetInt32(),
                    bowler.GetProperty("Scores").EnumerateArray().Sum(game => game.GetProperty("Score").GetInt32())))
                .ToList())
        ];
    }

    // The file has no ages: the side cut goes to four bowlers by their best score, then to the lowest scorers until it
    // has its 28 entries.
    private static HashSet<int> SideCutBowlers()
    {
        var bowlers = Squads.SelectMany(s => s)
            .GroupBy(e => e.Bowler)
            .Select(g => (Bowler: g.Key, Best: g.Max(e => e.Total), Entries: g.Count()))
            .OrderByDescending(b => b.Best)
            .ToList();

        var chosen = TopSideCutTotals.Select(total => bowlers.First(b => b.Best == total)).ToList();
        var entries = chosen.Sum(b => b.Entries);

        foreach (var bowler in bowlers.AsEnumerable().Reverse().Where(b => !chosen.Contains(b)))
        {
            if (entries + bowler.Entries <= SideCutEntries)
            {
                chosen.Add(bowler);
                entries += bowler.Entries;
            }
        }

        return [.. chosen.Select(b => b.Bowler)];
    }

    private static FinalsCut Calculate(FinalsCutRules rules, bool thirdSquadBowled = true)
    {
        var senior = SideCutBowlers();
        IReadOnlyList<IReadOnlyList<FinalsEntrySpec>> squads =
        [
            .. Squads.Select((squad, index) => squad
                .Select(e => new FinalsEntrySpec(
                    e.Bowler, thirdSquadBowled || index < 2 ? e.Total : null, senior.Contains(e.Bowler)))
                .ToList())
        ];

        return FinalsCutCalculator.Calculate(
            rules, FinalsCutFieldFactory.Create(squads, SquadCutRatio, poolRatios: [SideCutRatio]));
    }

    private static IEnumerable<int> Totals(IEnumerable<FinalsCutBowler> bowlers) => bowlers.Select(b => b.Total);

    [Fact(DisplayName = "1. The July 2026 Singles under the 2026 rules")]
    public void Calculate_ShouldMatchPrintedSheet_Under2026Rules()
    {
        // Arrange
        var rules = Rules2026;

        // Act
        var cut = Calculate(rules);

        // Assert
        cut.Entries.ShouldBe(161);
        cut.Bowlers.ShouldBe(118);
        cut.Field.ShouldBe(40);
        cut.FinalistCount.ShouldBe(40);
        cut.Squads.Select(s => (s.Entries, s.Spots, s.CutScore, s.Qualifiers.Count))
            .ShouldBe([(32, 5, 1083, 5), (80, 13, 1102, 13), (49, 8, 1107, 8)]);
        cut.Pools[0].Entries.ShouldBe(28);
        cut.Pools[0].Spots.ShouldBe(4);
        cut.Pools[0].Bowlers.Select(b => b.Total).ShouldBe([1098, 1055, 1041, 1040]);
        cut.Pools[0].Bowlers[0].Mark.ShouldBe(FinalsPoolMark.AtLarge);
        Totals(cut.AtLarge!.Bowlers).ShouldBe([1096, 1093, 1090, 1087, 1079, 1072, 1071, 1070, 1068, 1065]);
        cut.AtLarge.CutScoreWithoutSideCuts.ShouldBe(1058);
        Totals(cut.Cashers).ShouldBe([1058, 1058, 1058]);
        cut.Seeds.Take(6).Select(s => cut.BestTotals[s.CompetitorId!.Value])
            .ShouldBe([1249, 1227, 1127, 1210, 1209, 1203]);
    }

    [Fact(DisplayName = "2. The same scores under the 2027 rules give 35 finalists")]
    public void Calculate_ShouldAddSideCutSpots_Under2027Rules()
    {
        // Arrange
        var rules = Rules2027;

        // Act
        var cut = Calculate(rules);

        // Assert
        cut.Field.ShouldBe(32);
        cut.AtLarge!.Spots.ShouldBe(6);
        Totals(cut.AtLarge.Bowlers).ShouldBe([1098, 1096, 1093, 1090, 1087, 1079]);
        cut.Pools[0].Bowlers.Where(b => b.Mark == FinalsPoolMark.SideCutOnly).Select(b => b.Total)
            .ShouldBe([1055, 1041, 1040]);
        cut.FinalistCount.ShouldBe(35);
        cut.Cashers.ShouldBeEmpty();
    }

    [Fact(DisplayName = "3. With the third squad paid and not bowled")]
    public void Calculate_ShouldHoldThirdSquad_WhenNotBowled()
    {
        // Arrange
        var rules = Rules2027;

        // Act
        var cut = Calculate(rules, thirdSquadBowled: false);

        // Assert
        cut.IsProjected.ShouldBeTrue();
        cut.Entries.ShouldBe(161);
        cut.Field.ShouldBe(32);
        cut.Squads[2].Spots.ShouldBe(8);
        Totals(cut.AtLarge!.Bowlers).ShouldBe([1096, 1093, 1090, 1087, 1079, 1078]);
        cut.Pools[0].Bowlers.Where(b => b.Mark == FinalsPoolMark.SideCutOnly).Select(b => b.Total)
            .ShouldBe([1055, 1041, 1040, 1008]);
        cut.FinalistCount.ShouldBe(36);
        Totals(cut.FirstFiveOut).ShouldBe([1072, 1071, 1070, 1068, 1058]);
    }
}
