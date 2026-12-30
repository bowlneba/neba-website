using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain.FinalsCuts;

/// <summary>The numbered tests are the worked examples in docs/plans/cut-sheet-and-bracket.md.</summary>
[UnitTest]
[Component("Tournaments")]
public sealed class FinalsCutCalculatorTests
{
    private static readonly FinalsCutRules Rules2026 = new(FinalsFieldMethod.Steps, FinalsSideCutMethod.TakeAtLargeSpots, 0);
    private static readonly FinalsCutRules Rules2027 = new(FinalsFieldMethod.RoundedDown, FinalsSideCutMethod.AddSpots, 0);

    private static Ulid Id(int bowler) => FinalsCutFieldFactory.Id(bowler);

    private static IEnumerable<Ulid> Ids(params int[] bowlers) => bowlers.Select(Id);

    /// <summary>Bowlers numbered from <paramref name="first"/>, each a pin below the one before.</summary>
    private static List<FinalsEntrySpec> Run(int first, int count, int top, params bool?[] fits)
        => [.. Enumerable.Range(0, count).Select(i => new FinalsEntrySpec(first + i, top - i, fits))];

    /// <summary>A squad of the size given: the named entries, then filler that never reaches them.</summary>
    private static List<FinalsEntrySpec> SquadOf(int size, params FinalsEntrySpec[] named)
        => [.. named, .. Run(500, size - named.Length, 700)];

    private static FinalsCut Calculate(
        FinalsCutRules rules,
        IReadOnlyList<IReadOnlyList<FinalsEntrySpec>> squads,
        decimal? squadCutRatio = null,
        decimal? finalsRatio = 5m,
        IReadOnlyList<int>? poolRatios = null)
        => FinalsCutCalculator.Calculate(
            rules, FinalsCutFieldFactory.Create(squads, squadCutRatio, finalsRatio, poolRatios));

    [Theory(DisplayName = "4. One squad of 24")]
    [InlineData(true, 4, 1, 5, TestDisplayName = "2027: one at large spot is added")]
    [InlineData(false, 6, 2, 6, TestDisplayName = "2026: field 6")]
    public void Calculate_ShouldAlwaysHaveAnAtLargeSpot(bool roundedDown, int field, int atLarge, int finalists)
    {
        // Arrange
        var rules = roundedDown ? Rules2027 : Rules2026;

        // Act
        var cut = Calculate(rules, [Run(1, 24, 1000)]);

        // Assert
        cut.Field.ShouldBe(field);
        cut.Squads[0].Qualifiers.Count.ShouldBe(4);
        cut.AtLarge!.Spots.ShouldBe(atLarge);
        cut.FinalistCount.ShouldBe(finalists);
    }

    [Fact(DisplayName = "5. 47 entries in two squads")]
    public void Calculate_ShouldCutEachSquad_WhenTwoSquads()
    {
        // Arrange
        IReadOnlyList<IReadOnlyList<FinalsEntrySpec>> squads = [Run(1, 24, 1000), Run(101, 23, 975)];

        // Act
        var cut = Calculate(Rules2027, squads);

        // Assert
        cut.Field.ShouldBe(9);
        cut.Squads.Select(s => s.Qualifiers.Count).ShouldBe([4, 3]);
        cut.AtLarge!.Spots.ShouldBe(2);
    }

    [Fact(DisplayName = "6. More than 64 seeds 64 and the rest cash")]
    public void Calculate_ShouldCashSeedsPast64_WhenFieldIsLarger()
    {
        // Arrange
        IReadOnlyList<IReadOnlyList<FinalsEntrySpec>> squads =
            [Run(1, 86, 1500), Run(101, 86, 1400), Run(201, 86, 1300), Run(301, 85, 1200)];

        // Act
        var cut = Calculate(Rules2027, squads);

        // Assert
        cut.Field.ShouldBe(68);
        cut.FinalistCount.ShouldBe(64);
        cut.Seeds.Count.ShouldBe(64);
        cut.Cashers.Count.ShouldBe(4);
        cut.RollOffs.ShouldBeEmpty();
    }

    [Theory(DisplayName = "7 and 8. A side cut with no spot passes its entries on")]
    [InlineData(6, 0, 7, 1, 9, TestDisplayName = "7: six women, none spot")]
    [InlineData(7, 1, 5, 0, 9, TestDisplayName = "8: seven women keep their spot")]
    public void Calculate_ShouldRollEntriesDown_OnlyWhenNoSpot(
        int women, int womenSpots, int seniorEntries, int seniorSpots, int finalists)
    {
        // Arrange: two of the women are 50 or over, and five men are.
        var squad = Run(1, 40 - women - 5, 1000);
        squad.AddRange(Enumerable.Range(0, women).Select(i => new FinalsEntrySpec(100 + i, 800 - i, true, i < 2)));
        squad.AddRange(Run(200, 5, 700, false, true));

        // Act
        var cut = Calculate(Rules2027, [squad], poolRatios: [7, 7]);

        // Assert
        cut.Pools[0].Entries.ShouldBe(women);
        cut.Pools[0].Spots.ShouldBe(womenSpots);
        cut.Pools[1].Entries.ShouldBe(seniorEntries);
        cut.Pools[1].Spots.ShouldBe(seniorSpots);
        cut.FinalistCount.ShouldBe(finalists);
    }

    [Fact(DisplayName = "7. The pools say where entries counted")]
    public void Calculate_ShouldRecordTransfers_WhenPoolHasNoSpot()
    {
        // Arrange
        var squad = Run(1, 29, 1000);
        squad.AddRange(Enumerable.Range(0, 6).Select(i => new FinalsEntrySpec(100 + i, 800 - i, true, i < 2)));
        squad.AddRange(Run(200, 5, 700, false, true));

        // Act
        var cut = Calculate(Rules2027, [squad], poolRatios: [7, 7]);

        // Assert
        cut.Pools[0].CountedIn.ShouldBe([1]);
        cut.Pools[1].TakenIn.ShouldBe([new FinalsPoolTransfer(0, 2)]);
    }

    // Two squads of 10 spots each and 25 finalists. Bowler 1 is the repeat; squads run down from the top score given.
    private static FinalsCut TwoSquadsOfTen(int morning, int afternoon, params int[] alsoRepeats)
    {
        List<FinalsEntrySpec> first = [new(1, morning), .. Run(10, 61, 1200)];
        List<FinalsEntrySpec> second = [new(1, afternoon), .. Run(100, 62, 1195)];

        foreach (var repeat in alsoRepeats)
        {
            first[^repeat] = new(repeat, 1199);
            second[^repeat] = new(repeat, 1194);
        }

        return Calculate(Rules2027, [first, second]);
    }

    [Fact(DisplayName = "9. A bowler who advanced in the morning and leads the afternoon is one leader")]
    public void Calculate_ShouldSeedOnce_WhenRepeatLeadsAfternoon()
    {
        // Arrange and Act
        var cut = TwoSquadsOfTen(morning: 1193, afternoon: 1300);

        // Assert
        cut.Squads[0].Qualifiers.ShouldContain(q => q.CompetitorId == Id(1));
        cut.Squads[1].Qualifiers.Single(q => q.CompetitorId == Id(1)).AdvancedInSquadId.ShouldBe(cut.Squads[0].SquadId);
        cut.Squads.SelectMany(s => s.Qualifiers).Select(q => q.CompetitorId).Distinct().Count().ShouldBe(19);
        cut.AtLarge!.Spots.ShouldBe(6);
        cut.Seeds.Take(2).Select(s => s.CompetitorId!.Value).ShouldBe(Ids(1, 10));
        cut.Seeds.Count(s => s.CompetitorId == Id(1)).ShouldBe(1);
    }

    [Theory(DisplayName = "9. A bowler in both squads who leads neither is seeded on the higher score")]
    [InlineData(1192, 1193, 1193, TestDisplayName = "afternoon higher")]
    [InlineData(1193, 1192, 1193, TestDisplayName = "morning higher")]
    public void Calculate_ShouldSeedOnBestScore_WhenRepeatLeadsNeither(int morning, int afternoon, int expected)
    {
        // Arrange and Act
        var cut = TwoSquadsOfTen(morning, afternoon);

        // Assert
        cut.BestTotals[Id(1)].ShouldBe(expected);
        cut.Squads.SelectMany(s => s.Qualifiers).Select(q => q.CompetitorId).Distinct().Count().ShouldBe(19);
        cut.AtLarge!.Spots.ShouldBe(6);
    }

    [Fact(DisplayName = "9. The 11th bowler in a squad is not in its cut and can still make at large")]
    public void Calculate_ShouldLeaveEleventhToAtLarge_WhenSquadHasARepeat()
    {
        // Arrange and Act
        var cut = TwoSquadsOfTen(morning: 1300, afternoon: 1193);

        // Assert: the morning's 11th bowler is number 19.
        cut.Squads[0].Qualifiers.ShouldNotContain(q => q.CompetitorId == Id(19));
        cut.AtLarge!.Bowlers.ShouldContain(b => b.CompetitorId == Id(19));
    }

    [Fact(DisplayName = "9. Two repeats leave 18 from squads and 7 at large")]
    public void Calculate_ShouldAddAtLarge_WhenTwoRepeats()
    {
        // Arrange and Act
        var cut = TwoSquadsOfTen(1193, 1300, alsoRepeats: 2);

        // Assert
        cut.Squads.SelectMany(s => s.Qualifiers).Select(q => q.CompetitorId).Distinct().Count().ShouldBe(18);
        cut.AtLarge!.Spots.ShouldBe(7);
    }

    [Fact(DisplayName = "9. Everyone tied at a squad's line advances, with the repeat counted as usual")]
    public void Calculate_ShouldAdvanceAllTied_AtSquadLine()
    {
        // Arrange: bowlers 18 and 19 are both on the 10th score of the morning.
        List<FinalsEntrySpec> first = [new(1, 1300), .. Run(10, 61, 1200)];
        first[10] = new(19, 1192);
        List<FinalsEntrySpec> second = [new(1, 1193), .. Run(100, 62, 1195)];

        // Act
        var cut = Calculate(Rules2027, [first, second]);

        // Assert
        cut.Squads[0].Qualifiers.Count.ShouldBe(11);
        cut.Squads[1].Qualifiers.Count.ShouldBe(10);
        cut.AtLarge!.Spots.ShouldBe(5);
    }

    [Fact(DisplayName = "10. A leader who scored higher elsewhere is seeded with the leaders on that score")]
    public void Calculate_ShouldSeedLeaderOnBestScore()
    {
        // Arrange: bowler 1 is 5th in the morning on 1100 and leads the afternoon on 1080.
        List<FinalsEntrySpec> morning =
            [new(10, 1120), new(11, 1110), new(12, 1108), new(13, 1105), new(1, 1100), .. Run(20, 55, 1000)];
        List<FinalsEntrySpec> afternoon = [new(1, 1080), .. Run(100, 59, 1070)];

        // Act
        var cut = Calculate(Rules2027, [morning, afternoon]);

        // Assert
        cut.Seeds[0].CompetitorId.ShouldBe(Id(10));
        cut.Seeds[1].CompetitorId.ShouldBe(Id(1));
        cut.BestTotals[Id(1)].ShouldBe(1100);
    }

    // 2027: field 7 from 35 entries, 5 from the squad, so 2 at large. The first is 1060, leaving one.
    private static FinalsCut AtLargeTieWithSenior(params int[] tied)
    {
        List<FinalsEntrySpec> named = [.. Run(1, 5, 1200), new(10, 1060)];
        named.Add(new(tied[0], 1050, true));
        named.AddRange(tied.Skip(1).Select(bowler => new FinalsEntrySpec(bowler, 1050)));
        named.AddRange(Run(300, 6, 600, true));

        return Calculate(Rules2027, [SquadOf(35, [.. named])], poolRatios: [7]);
    }

    [Fact(DisplayName = "11. A tied Senior takes the open side cut spot, so there is no roll-off")]
    public void Calculate_ShouldNotRollOff_WhenSideCutTakesOneOfTheTied()
    {
        // Arrange and Act
        var cut = AtLargeTieWithSenior(20, 21);

        // Assert
        cut.RollOffs.ShouldBeEmpty();
        cut.Pools[0].Bowlers.Select(b => b.CompetitorId).ShouldBe(Ids(20));
        cut.AtLarge!.Bowlers.Select(b => b.CompetitorId).ShouldBe(Ids(10, 21));
    }

    [Fact(DisplayName = "11. With a third bowler tied, the two others roll off for one spot")]
    public void Calculate_ShouldRollOff_WhenMoreTiedThanSpots()
    {
        // Arrange and Act
        var cut = AtLargeTieWithSenior(20, 21, 22);

        // Assert
        var rollOff = cut.RollOffs.ShouldHaveSingleItem();
        rollOff.Bowlers.ShouldBe(Ids(21, 22));
        rollOff.Spots.ShouldBe(1);
        cut.Pools[0].Bowlers.Select(b => b.CompetitorId).ShouldBe(Ids(20));
    }

    [Fact(DisplayName = "12. Two Seniors tied above the at large line need no roll-off")]
    public void Calculate_ShouldNotRollOff_WhenTiedSeniorsAreAboveTheLine()
    {
        // Arrange: field 8, 4 from the squad.
        var squad = SquadOf(40,
        [
            .. Run(1, 4, 1200), new(10, 1098, true), new(11, 1098, true), new(12, 1070), new(13, 1065), new(14, 1060),
            .. Run(300, 5, 600, true),
        ]);

        // Act
        var cut = Calculate(Rules2026, [squad], squadCutRatio: 10, poolRatios: [7]);

        // Assert
        cut.RollOffs.ShouldBeEmpty();
        cut.Pools[0].Bowlers.Select(b => b.CompetitorId).ShouldBe(Ids(10));
        cut.AtLarge!.Bowlers.Select(b => b.CompetitorId).ShouldBe(Ids(11, 12, 13));
        cut.FinalistCount.ShouldBe(8);
    }

    [Theory(DisplayName = "13. Two Seniors tied at the line are both in, and a third bowler brings a roll-off")]
    [InlineData(false, TestDisplayName = "two Seniors")]
    [InlineData(true, TestDisplayName = "two Seniors and another")]
    public void Calculate_ShouldUseSideCutSpotFirst_WhenTiedAtTheLine(bool third)
    {
        // Arrange: field 5, 4 from the squad.
        var squad = SquadOf(25,
        [
            .. Run(1, 4, 1200), new(10, 1050, true), new(11, 1050, true), new(12, third ? 1050 : 1040),
            .. Run(300, 5, 600, true),
        ]);

        // Act
        var cut = Calculate(Rules2027, [squad], poolRatios: [7]);

        // Assert
        if (third)
        {
            var rollOff = cut.RollOffs.ShouldHaveSingleItem();
            rollOff.Bowlers.ShouldBe(Ids(10, 11, 12));
            rollOff.Spots.ShouldBe(2);
            rollOff.Minimums.ShouldBe([new FinalsPoolMinimum(0, 1)]);
        }
        else
        {
            cut.RollOffs.ShouldBeEmpty();
            cut.Pools[0].Bowlers.Select(b => b.CompetitorId).ShouldBe(Ids(10));
            cut.AtLarge!.Bowlers.Select(b => b.CompetitorId).ShouldBe(Ids(11));
        }
    }

    [Fact(DisplayName = "14. In 2026 a tie on the line rolls off with the side cut's minimum")]
    public void Calculate_ShouldRollOffWithMinimum_In2026()
    {
        // Arrange: field 8, 5 from the squad.
        var squad = SquadOf(40,
        [
            .. Run(1, 5, 1200), new(10, 1080), new(11, 1060, true), new(12, 1060, true), new(13, 1060),
            .. Run(300, 5, 600, true),
        ]);

        // Act
        var cut = Calculate(Rules2026, [squad], squadCutRatio: 8, poolRatios: [7]);

        // Assert
        cut.AtLarge!.Bowlers.Select(b => b.CompetitorId).ShouldBe(Ids(10));
        var rollOff = cut.RollOffs.ShouldHaveSingleItem();
        rollOff.Bowlers.ShouldBe(Ids(11, 12, 13));
        rollOff.Spots.ShouldBe(2);
        rollOff.Minimums.ShouldBe([new FinalsPoolMinimum(0, 1)]);
        cut.FinalistCount.ShouldBe(8);
    }

    [Fact(DisplayName = "15. A squad tie that uses up the field still leaves one at large spot")]
    public void Calculate_ShouldAddAtLarge_WhenSquadTieFillsField()
    {
        // Arrange
        List<FinalsEntrySpec> squad =
        [
            .. Run(1, 3, 1200),
            new(4, 1100), new(5, 1100), new(6, 1100),
            .. Run(10, 18, 1000),
        ];

        // Act
        var cut = Calculate(Rules2027, [squad]);

        // Assert
        cut.Field.ShouldBe(4);
        cut.Squads[0].Qualifiers.Count.ShouldBe(6);
        cut.AtLarge!.Spots.ShouldBe(1);
        cut.FinalistCount.ShouldBe(7);
    }

    [Fact(DisplayName = "16. Open side cut spots left over go to the next best in the side cut")]
    public void Calculate_ShouldFillSecondSideCutSpot_BelowTheTie()
    {
        // Arrange: field 5, 4 from the squad, two Senior spots from 14 entries.
        var squad = SquadOf(25,
        [
            .. Run(1, 4, 1200), new(10, 1050, true), new(11, 1050), new(12, 1050), new(13, 1030, true),
            .. Run(300, 12, 600, true),
        ]);

        // Act
        var cut = Calculate(Rules2027, [squad], poolRatios: [7]);

        // Assert
        var rollOff = cut.RollOffs.ShouldHaveSingleItem();
        rollOff.Bowlers.ShouldBe(Ids(11, 12));
        rollOff.Spots.ShouldBe(1);
        cut.Pools[0].Bowlers.Select(b => b.CompetitorId).ShouldBe(Ids(10, 13));
        cut.Pools[0].CutScore.ShouldBe(1030);
    }

    [Fact(DisplayName = "17. The 2026 Tournament of Champions has at least 16")]
    public void Calculate_ShouldRaiseToMinimumField()
    {
        // Arrange
        var rules = Rules2026 with { MinimumField = 16 };

        // Act
        var cut = Calculate(rules, [Run(1, 60, 1200)]);

        // Assert
        cut.Field.ShouldBe(16);
        cut.FinalistCount.ShouldBe(16);
    }

    [Theory(DisplayName = "18. With no finals ratio there is no at large")]
    [InlineData(false, 4, TestDisplayName = "squad only")]
    [InlineData(true, 5, TestDisplayName = "side cut adds one")]
    public void Calculate_ShouldHaveNoAtLarge_WhenNoFinalsRatio(bool sideCut, int finalists)
    {
        // Arrange
        var squad = Run(1, 17, 1200);
        squad.AddRange(Run(300, 7, 600, true));
        IReadOnlyList<int> pools = sideCut ? [7] : [];

        foreach (var rules in new[] { Rules2026, Rules2027 })
        {
            // Act
            var cut = Calculate(rules, [squad], finalsRatio: null, poolRatios: pools);

            // Assert
            cut.Field.ShouldBeNull();
            cut.AtLarge.ShouldBeNull();
            cut.Cashers.ShouldBeEmpty();
            cut.FinalistCount.ShouldBe(finalists);
            cut.Pools.SelectMany(p => p.Bowlers).ShouldAllBe(b => b.Mark == FinalsPoolMark.SideCutOnly);
        }
    }

    [Fact(DisplayName = "A tie for the last side cut spot below the line is a roll-off within the side cut")]
    public void Calculate_ShouldRollOffWithinPool_WhenTiedBelowTheLine()
    {
        // Arrange
        var squad = SquadOf(25,
        [
            .. Run(1, 4, 1200), new(10, 1080), new(11, 1000, true), new(12, 1000, true), .. Run(300, 5, 600, true),
        ]);

        // Act
        var cut = Calculate(Rules2027, [squad], poolRatios: [7]);

        // Assert
        var rollOff = cut.RollOffs.ShouldHaveSingleItem();
        rollOff.Kind.ShouldBe(FinalsRollOffKind.SideCut);
        rollOff.Pool.ShouldBe(0);
        rollOff.Bowlers.ShouldBe(Ids(11, 12));
        cut.Pools[0].Bowlers.ShouldBeEmpty();
        cut.Pools[0].CutScore.ShouldBe(1000);
        cut.FinalistCount.ShouldBe(6);
    }

    [Fact(DisplayName = "A tie across seeds 64 and 65 is a roll-off")]
    public void Calculate_ShouldRollOff_WhenTieCrossesLastSeed()
    {
        // Arrange: 343 entries in one squad, field 68, with the 64th and 65th scores level.
        var squad = Run(1, 343, 1500);
        squad[64] = new(65, squad[63].Total);

        // Act
        var cut = Calculate(Rules2027, [squad]);

        // Assert
        var rollOff = cut.RollOffs.ShouldHaveSingleItem();
        rollOff.Kind.ShouldBe(FinalsRollOffKind.LastSeed);
        rollOff.Bowlers.ShouldBe(Ids(64, 65));
        rollOff.Spots.ShouldBe(1);
        cut.Seeds.Count.ShouldBe(64);
        cut.Seeds[63].RollOff.ShouldBe(rollOff);
    }

    [Theory(DisplayName = "An unknown answer ends the search unless an earlier side cut kept the entry")]
    [InlineData(7, 0, TestDisplayName = "the pool before it has a spot")]
    [InlineData(6, 1, TestDisplayName = "the pool before it has none")]
    public void Calculate_ShouldCountUnknown_OnlyWhenReached(int women, int unknown)
    {
        // Arrange: one woman has no birth date, so Senior cannot be answered for her.
        var squad = Run(1, 40 - women, 1000);
        squad.Add(new(100, 800, true, null));
        squad.AddRange(Run(101, women - 1, 700, true, false));

        // Act
        var cut = Calculate(Rules2027, [squad], poolRatios: [7, 7]);

        // Assert
        cut.UnknownCount.ShouldBe(unknown);
    }

    [Fact(DisplayName = "A squad still to bowl holds its spots and lists the first five out")]
    public void Calculate_ShouldHoldSpots_WhenSquadStillToBowl()
    {
        // Arrange
        List<FinalsEntrySpec> unbowled = [.. Enumerable.Range(100, 24).Select(bowler => new FinalsEntrySpec(bowler))];

        // Act
        var cut = Calculate(Rules2027, [Run(1, 24, 1000), unbowled]);

        // Assert
        cut.IsProjected.ShouldBeTrue();
        cut.Squads[1].IsScored.ShouldBeFalse();
        cut.Squads[1].Spots.ShouldBe(4);
        cut.Squads[1].Qualifiers.ShouldBeEmpty();
        cut.AtLarge!.Spots.ShouldBe(1);
        cut.FinalistCount.ShouldBe(9);
        cut.Seeds.ShouldBeEmpty();
        cut.FirstFiveOut.Select(b => b.CompetitorId).ShouldBe(Ids(6, 7, 8, 9, 10));
    }

    [Fact(DisplayName = "An empty squad is ignored")]
    public void Calculate_ShouldIgnoreSquad_WhenNobodyEntered()
    {
        // Arrange
        IReadOnlyList<IReadOnlyList<FinalsEntrySpec>> squads = [Run(1, 24, 1000), []];

        // Act
        var cut = Calculate(Rules2027, squads);

        // Assert
        cut.IsProjected.ShouldBeFalse();
        cut.Squads.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A bowler with no score never advances")]
    public void Calculate_ShouldNotAdvance_WhenPaidWithNoScore()
    {
        // Arrange
        List<FinalsEntrySpec> squad = [.. Run(1, 3, 1000), new(50), new(51), new(52)];

        // Act: a finals ratio of 1 leaves more places than there are scores.
        var cut = Calculate(Rules2027, [squad], finalsRatio: 1m);

        // Assert
        cut.Seeds.Select(s => s.CompetitorId!.Value).ShouldBe(Ids(1, 2, 3), ignoreOrder: true);
    }

    [Theory(DisplayName = "The 2026 field rises to the next step")]
    [InlineData(20, 4)]
    [InlineData(21, 6)]
    [InlineData(160, 32)]
    [InlineData(161, 40)]
    [InlineData(320, 64)]
    [InlineData(321, 64)]
    public void Calculate_ShouldCountFieldInSteps(int entries, int field)
    {
        // Arrange
        var squad = Run(1, entries, 2000);

        // Act
        var cut = Calculate(Rules2026, [squad]);

        // Assert
        cut.Field.ShouldBe(field);
    }


    [Fact(DisplayName = "More held spots than the bracket holds should not fail")]
    public void Calculate_ShouldNotFail_WhenHeldSpotsPassTheBracket()
    {
        // Arrange
        IReadOnlyList<IReadOnlyList<FinalsEntrySpec>> squads =
            [[.. Enumerable.Range(1, 70).Select(bowler => new FinalsEntrySpec(bowler, null))]];
        var field = FinalsCutFieldFactory.Create(squads, 1m);

        // Act
        var cut = FinalsCutCalculator.Calculate(new FinalsCutRules(FinalsFieldMethod.Steps, FinalsSideCutMethod.AddSpots, 0), field);

        // Assert
        cut.IsProjected.ShouldBeTrue();
        cut.FinalistCount.ShouldBe(70);
    }
}