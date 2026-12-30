using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Legacy;

namespace Neba.Api.Tests.Legacy.Tournaments;

[UnitTest]
[Component("Tournaments.MatchPlay")]
public sealed class LegacyMatchPlayBuilderTests
{
    private const int Eliminator = 1;
    private const int Masters = 6;

    // In these fields a bowler's Software id is their seed, and the higher seed wins.

    [Fact(DisplayName = "A bracket is seeded from the order of the opening round")]
    public void Build_ShouldSeedFromOpeningOrder_ForBracket()
    {
        // Arrange
        var rows = Bracket(8);

        // Act
        var definition = Build(rows);

        // Assert
        definition.Matches.Count.ShouldBe(7);
        Seeds(definition, rows).ShouldBe(Enumerable.Range(1, 8).ToDictionary(i => i, i => (int?)i), ignoreOrder: true);
        definition.Matches.ShouldAllBe(match => match.BracketSide == null && match.AdvancingCount == 1);
    }

    [Theory(DisplayName = "Byes and play-in winners take their places in the first full round")]
    [InlineData(6, TestDisplayName = "6")]
    [InlineData(12, TestDisplayName = "12")]
    [InlineData(24, TestDisplayName = "24")]
    [InlineData(40, TestDisplayName = "40")]
    [InlineData(56, TestDisplayName = "56")]
    [InlineData(3, TestDisplayName = "3")]
    [InlineData(33, TestDisplayName = "33")]
    [InlineData(35, TestDisplayName = "35")]
    [InlineData(63, TestDisplayName = "63")]
    public void Build_ShouldPlaceByesAndPlayInWinners_ForFieldSize(int field)
    {
        // Arrange
        var rows = Bracket(field);

        // Act
        var definition = Build(rows);

        // Assert
        definition.Matches.Count.ShouldBe(field - 1);
        Seeds(definition, rows).ShouldBe(Enumerable.Range(1, field).ToDictionary(i => i, i => (int?)i), ignoreOrder: true);
    }

    [Fact(DisplayName = "A later round pasted out of order is paired from the winners")]
    public void Build_ShouldPairFromWinners_WhenLaterRoundWasPastedLate()
    {
        // Arrange
        var rows = Bracket(16);
        var reversed = rows.Where(r => r.Round == 8).Reverse().ToList();
        var late = rows.Where(r => r.Round != 8)
            .Concat(reversed.Select((r, i) => r with { Id = 1000 + i }))
            .ToList();

        // Act
        var definition = Build(late);

        // Assert
        definition.Matches.Where(m => m.Round == 8).Select(m => Legacy(m, late).Order().ToArray())
            .ShouldBe([[1, 8], [4, 5], [2, 7], [3, 6]]);
    }

    [Theory(DisplayName = "A short opening round waits")]
    [InlineData(8, TestDisplayName = "Full field")]
    [InlineData(12, TestDisplayName = "Play-ins")]
    public void Build_ShouldWait_WhenOpeningRoundIsShort(int field)
    {
        // Arrange
        var rows = Bracket(field).Where(r => r.Round == field).SkipLast(1).ToList();

        // Act
        var result = TryBuild(rows);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(LegacyMatchPlayBuild.Wait);
    }

    [Fact(DisplayName = "A short first full round saves the play-ins only")]
    public void Build_ShouldSaveOnlyPlayIns_WhenFirstFullRoundIsShort()
    {
        // Arrange
        var all = Bracket(12);
        List<LegacyMatchPlayRow> rows = [.. all.Where(r => r.Round == 12), .. all.Where(r => r.Round == 8).SkipLast(1)];

        // Act
        var definition = Build(rows);

        // Assert
        definition.Matches.Select(m => (int)m.Round).ShouldBe([12, 12, 12, 12]);
    }

    [Fact(DisplayName = "A short latest round saves its complete matches")]
    public void Build_ShouldSaveCompleteMatches_WhenLatestRoundIsShort()
    {
        // Arrange
        var rows = Bracket(8).Where(r => r.Round != 2).SkipLast(1).ToList();

        // Act
        var definition = Build(rows);

        // Assert
        definition.Matches.Count(m => m.Round == 8).ShouldBe(4);
        definition.Matches.Count(m => m.Round == 4).ShouldBe(1);
    }

    [Fact(DisplayName = "A short round with a later one fails")]
    public void Build_ShouldFail_WhenEarlierRoundIsIncomplete()
    {
        // Arrange
        var rows = Bracket(8);
        rows.Remove(rows.First(r => r.Round == 4));

        // Act
        var result = TryBuild(rows);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.IncompleteEarlierRound");
    }

    [Fact(DisplayName = "An opening round entered winners first fails")]
    public void Build_ShouldFail_WhenEnteredWinnersThenLosers()
    {
        // Arrange
        var rows = Bracket(8).Where(r => r.Round == 8)
            .OrderByDescending(r => r.Winner)
            .Select((r, i) => r with { Id = i + 1 })
            .ToList();

        // Act
        var result = TryBuild(rows);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.WinnerCount");
    }

    [Theory(DisplayName = "A winner who scored less fails")]
    [InlineData(0, TestDisplayName = "Bracket")]
    [InlineData(Eliminator, TestDisplayName = "Eliminator")]
    public void Build_ShouldFail_WhenLowerScoreWon(int format)
    {
        // Arrange
        List<LegacyMatchPlayRow> rows = [Row(1, 1, 2, 180, true), Row(2, 2, 2, 190, false)];

        // Act
        var result = TryBuild(rows, finalsFormat: format);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.LowerScoreWon");
    }

    [Theory(DisplayName = "A round code that does not fit the field fails")]
    [InlineData(0, TestDisplayName = "Bracket")]
    [InlineData(Eliminator, TestDisplayName = "Eliminator")]
    [InlineData(Masters, TestDisplayName = "Masters")]
    public void Build_ShouldFail_WhenRoundCodeIsUnknown(int kind)
    {
        // Arrange
        List<LegacyMatchPlayRow> rows = [Row(1, 1, 65, 200, true), Row(2, 2, 65, 190, false)];
        var finalsFormat = kind == Eliminator ? Eliminator : 0;
        var type = kind == Masters ? Masters : 0;

        // Act
        var result = TryBuild(rows, finalsFormat, type);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.UnknownRound");
    }

    [Fact(DisplayName = "A round that is not part of the field fails")]
    public void Build_ShouldFail_WhenARoundDoesNotBelongToTheField()
    {
        // Arrange
        var rows = Bracket(33);
        rows.Add(Row(99_999, 999, 10, 150, false));

        // Act
        var result = TryBuild(rows);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.UnknownRound");
    }

    [Fact(DisplayName = "A tie is allowed, as a roll-off decides it")]
    public void Build_ShouldAllowTiedScore()
    {
        // Arrange
        List<LegacyMatchPlayRow> rows = [Row(1, 1, 2, 200, true), Row(2, 2, 2, 200, false)];

        // Act
        var definition = Build(rows);

        // Assert
        definition.Matches.ShouldHaveSingleItem();
    }

    [Theory(DisplayName = "An eliminator round is one match and half advance")]
    [InlineData(8, new[] { 4, 2, 1 }, TestDisplayName = "8")]
    [InlineData(12, new[] { 4, 4, 2, 1 }, TestDisplayName = "12, with byes")]
    [InlineData(35, new[] { 3, 16, 8, 4, 2, 1 }, TestDisplayName = "35, with byes")]
    public void Build_ShouldHalveEachRound_ForEliminator(int field, int[] advancing)
    {
        // Arrange
        var rows = EliminatorRows(field);

        // Act
        var definition = Build(rows, finalsFormat: Eliminator);

        // Assert
        definition.Matches.Select(m => (int)m.AdvancingCount).ShouldBe(advancing);
        definition.Matches.ShouldAllBe(m => m.MatchNumber == 1);
        definition.Finalists.Count.ShouldBe(field);
        definition.Finalists.ShouldAllBe(f => f.Seed == null);
    }

    [Fact(DisplayName = "The order of an eliminator's rows does not matter")]
    public void Build_ShouldIgnoreRowOrder_ForEliminator()
    {
        // Arrange
        var rows = EliminatorRows(8);
        var shuffled = rows.AsEnumerable().Reverse().Select((r, i) => r with { Id = i + 1 }).ToList();

        // Act
        var definition = Build(shuffled, finalsFormat: Eliminator);

        // Assert
        definition.Matches.Select(m => Legacy(m, shuffled).Order().ToArray())
            .ShouldBe(Build(rows, finalsFormat: Eliminator).Matches.Select(m => Legacy(m, rows).Order().ToArray()));
    }

    [Fact(DisplayName = "A short latest eliminator round is left out whole")]
    public void Build_ShouldOmitShortRound_ForEliminator()
    {
        // Arrange
        var rows = EliminatorRows(8).Where(r => r.Round != 2).SkipLast(1).ToList();

        // Act
        var definition = Build(rows, finalsFormat: Eliminator);

        // Assert
        definition.Matches.ShouldHaveSingleItem().Round.ShouldBe((short)8);
    }

    [Fact(DisplayName = "A score of 1 is a forfeit with no game")]
    public void Build_ShouldMarkForfeitWithoutScore_WhenScoreIsOne()
    {
        // Arrange
        List<LegacyMatchPlayRow> rows = [Row(1, 1, 2, 200, true), Row(2, 2, 2, 1, false)];

        // Act
        var loser = Build(rows).Matches[0].Competitors.Single(c => !c.Won);

        // Assert
        loser.Forfeited.ShouldBeTrue();
        loser.Scores.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A score of 0 is no score")]
    public void Build_ShouldRecordNoScore_WhenScoreIsZero()
    {
        // Arrange
        List<LegacyMatchPlayRow> rows = [Row(1, 1, 2, 200, true), Row(2, 2, 2, 0, false)];

        // Act
        var loser = Build(rows).Matches[0].Competitors.Single(c => !c.Won);

        // Assert
        loser.Forfeited.ShouldBeFalse();
        loser.Scores.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Two games come from the high game and the rest")]
    public void Build_ShouldSplitTwoGames()
    {
        // Arrange
        List<LegacyMatchPlayRow> rows =
        [
            LegacyMatchPlayRowFactory.Create(id: 1, bowlerId: 1, score: 420, games: 2, highGame: 230),
            LegacyMatchPlayRowFactory.Create(id: 2, bowlerId: 2, score: 400, games: 2, highGame: 210, winner: false),
        ];

        // Act
        var winner = Build(rows).Matches[0].Competitors.Single(c => c.Won);

        // Assert
        winner.Scores.Select(s => ((int)s.GameNumber, s.Score)).ShouldBe([(1, 230), (2, 190)]);
    }

    [Fact(DisplayName = "Results with no scores are accepted")]
    public void Build_ShouldAcceptRowsWithNoScores()
    {
        // Arrange
        var rows = Bracket(8).ConvertAll(r => r with { Score = 0, Games = 0, HighGame = 0 });

        // Act
        var definition = Build(rows);

        // Assert
        definition.Matches.Count.ShouldBe(7);
        definition.Matches.SelectMany(m => m.Competitors).ShouldAllBe(c => c.Scores.Count == 0);
    }

    [Fact(DisplayName = "The 2023 Masters builds 31 matches")]
    public void Build_ShouldBuild31Matches_ForMasters2023()
    {
        // Arrange
        var rows = LegacyMatchPlaySamples.Masters2023();

        // Act
        var definition = Build(rows, type: Masters);

        // Assert
        definition.Matches.Count.ShouldBe(31);
        definition.Finalists.Count.ShouldBe(16);
        definition.Matches.Count(m => m.BracketSide == MatchBracketSide.Winners).ShouldBe(15);
        definition.Matches.Count(m => m.BracketSide == MatchBracketSide.Losers).ShouldBe(15);
    }

    [Fact(DisplayName = "The 2024 Masters builds 30 matches")]
    public void Build_ShouldBuild30Matches_ForMasters2024()
    {
        // Arrange
        var rows = LegacyMatchPlaySamples.Masters2024();

        // Act
        var definition = Build(rows, type: Masters);

        // Assert
        definition.Matches.Count.ShouldBe(30);
        definition.Matches.Count(m => m.BracketSide == MatchBracketSide.Final).ShouldBe(1);
    }

    [Fact(DisplayName = "The second final is the losers bracket's seventh round")]
    public void Build_ShouldStoreSecondFinalAsLosersRoundSeven()
    {
        // Arrange
        var rows = LegacyMatchPlaySamples.Masters2023();

        // Act
        var definition = Build(rows, type: Masters);

        // Assert
        var second = definition.Matches.Single(m => m.BracketSide == MatchBracketSide.Losers && m.Round == 7);
        Legacy(second, rows).Order().ShouldBe([1236, 3554]);
    }

    [Fact(DisplayName = "A second final fails when the winners bracket winner won the first")]
    public void Build_ShouldFail_WhenSecondFinalIsNotDue()
    {
        // Arrange
        // Swap the first final's scores and winner, so 1236 (the winners bracket winner) takes it.
        var rows = LegacyMatchPlaySamples.Masters2023()
            .Select(r => r.Round != 105
                ? r
                : r with { Winner = r.BowlerId == 1236, Score = 468 - r.Score })
            .ToList();

        // Act
        var result = TryBuild(rows, type: Masters);

        // Assert
        result.FirstError.ShouldBe(LegacyMatchPlayErrors.SecondFinalNotDue);
    }

    [Fact(DisplayName = "A short latest Masters round is left out whole")]
    public void Build_ShouldOmitShortRound_ForMasters()
    {
        // Arrange
        var rows = LegacyMatchPlaySamples.Masters2023().Where(r => r.Round == 101).SkipLast(1).ToList();
        List<LegacyMatchPlayRow> withFullFirst = [.. LegacyMatchPlaySamples.Masters2023().Where(r => r.Round == 101),
            .. LegacyMatchPlaySamples.Masters2023().Where(r => r.Round == 102).SkipLast(1)];

        // Act
        var short101 = TryBuild(rows, type: Masters);
        var short102 = Build(withFullFirst, type: Masters);

        // Assert
        short101.Value.ShouldBe(LegacyMatchPlayBuild.Wait);
        short102.Matches.Count.ShouldBe(8);
    }

    [Fact(DisplayName = "Round 999 is a round robin")]
    public void Build_ShouldReturnRoundRobin_ForCode999()
    {
        // Arrange
        List<LegacyMatchPlayRow> rows = [Row(1, 1, 999, 200, true)];

        // Act
        var result = TryBuild(rows);

        // Assert
        result.Value.IsRoundRobin.ShouldBeTrue();
    }

    [Fact(DisplayName = "A row with round 0 fails")]
    public void Build_ShouldFail_WhenARowHasRoundZero()
    {
        // Arrange
        List<LegacyMatchPlayRow> rows = [Row(1, 1, 0, 200, true)];

        // Act
        var result = TryBuild(rows);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.NoRound");
    }

    [Theory(DisplayName = "Bad rows fail")]
    [InlineData(3, 200, 1, "MatchPlaySync.TooManyGames", TestDisplayName = "Three games")]
    [InlineData(1, 1, 1, "MatchPlaySync.ForfeitWon", TestDisplayName = "Forfeit marked a win")]
    [InlineData(1, 200, 2, "MatchPlaySync.DuplicateRow", TestDisplayName = "Bowler twice in a round")]
    public void Build_ShouldFail_WhenARowIsBad(int games, int score, int copies, string code)
    {
        // Arrange
        var rows = Enumerable.Range(1, copies)
            .Select(id => LegacyMatchPlayRowFactory.Create(id: id, score: score, games: games))
            .ToList();

        // Act
        var result = TryBuild(rows);

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "No rows clears match play")]
    public void Build_ShouldReturnEmpty_WhenThereAreNoRows()
    {
        // Arrange & Act
        var result = TryBuild([]);

        // Assert
        result.Value.Definition.ShouldBe(MatchPlayDefinition.Empty);
    }

    [Theory(DisplayName = "A bowler who did not earn a place in a round fails")]
    [InlineData("later round", TestDisplayName = "Bracket, later round")]
    [InlineData("first full round", TestDisplayName = "Bracket, play-in loser in a bye slot")]
    [InlineData("eliminator", TestDisplayName = "Eliminator")]
    [InlineData("masters", TestDisplayName = "Masters")]
    public void Build_ShouldFail_WhenABowlerDidNotAdvance(string kind)
    {
        // Arrange
        List<LegacyMatchPlayRow> rows = kind switch
        {
            "later round" => ReplaceBowler(Bracket(8), round: 4, from: 1, to: 8),
            "first full round" => ReplaceBowler(Bracket(12), round: 8, from: 1, to: 12),
            "eliminator" => ReplaceBowler(EliminatorRows(8), round: 4, from: 1, to: 8),
            // 4234 and 1739 change places, so neither winners bracket pair comes from consecutive matches.
            _ => [.. LegacyMatchPlaySamples.Masters2023().Select(r => r.Round != 102 ? r : r with
            {
                BowlerId = r.BowlerId switch { 4234 => 1739, 1739 => 4234, _ => r.BowlerId },
            })],
        };

        // Act
        var result = TryBuild(
            rows, finalsFormat: kind == "eliminator" ? Eliminator : 0, type: kind == "masters" ? Masters : 0);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.UnexpectedBowler");
    }

    [Theory(DisplayName = "A round with more rows than places fails")]
    [InlineData(0, TestDisplayName = "Bracket")]
    [InlineData(Eliminator, TestDisplayName = "Eliminator")]
    [InlineData(Masters, TestDisplayName = "Masters")]
    public void Build_ShouldFail_WhenARoundHasTooManyRows(int kind)
    {
        // Arrange
        var rows = kind switch
        {
            Masters => [.. LegacyMatchPlaySamples.Masters2023()],
            Eliminator => EliminatorRows(8),
            _ => Bracket(8),
        };
        rows.Add(Row(99_999, 999, kind == Masters ? 105 : 2, 150, false));

        // Act
        var result = TryBuild(
            rows, finalsFormat: kind == Eliminator ? Eliminator : 0, type: kind == Masters ? Masters : 0);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.TooManyRows");
    }

    [Fact(DisplayName = "An eliminator winner who is missing from the next round fails")]
    public void Build_ShouldFail_WhenAnEliminatorWinnerIsMissing()
    {
        // Arrange
        // 13 never bowled the play-in round, so is not a stray; 5 won it and is gone.
        var rows = ReplaceBowler(EliminatorRows(12), round: 8, from: 5, to: 13);

        // Act
        var result = TryBuild(rows, finalsFormat: Eliminator);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.WinnerCount");
    }

    [Fact(DisplayName = "An eliminator round where fewer than half win fails")]
    public void Build_ShouldFail_WhenHalfOfAnEliminatorRoundDidNotWin()
    {
        // Arrange
        var rows = EliminatorRows(8).ConvertAll(r => r.Round == 2 ? r with { Winner = false } : r);

        // Act
        var result = TryBuild(rows, finalsFormat: Eliminator);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.WinnerCount");
    }

    [Theory(DisplayName = "A round that is needed by a later one and is not complete fails")]
    [InlineData("short eliminator", TestDisplayName = "Eliminator, short round")]
    [InlineData("missing eliminator", TestDisplayName = "Eliminator, missing round")]
    [InlineData("masters", TestDisplayName = "Masters, missing feeder")]
    public void Build_ShouldFail_WhenAFeederRoundIsIncomplete(string kind)
    {
        // Arrange
        var eliminator = EliminatorRows(8);
        List<LegacyMatchPlayRow> rows = kind switch
        {
            "short eliminator" => [.. eliminator.Where(r => r != eliminator.First(x => x.Round == 4))],
            "missing eliminator" => [.. eliminator.Where(r => r.Round != 4)],
            _ => [.. LegacyMatchPlaySamples.Masters2023().Where(r => r.Round != 101)],
        };

        // Act
        var result = TryBuild(
            rows, finalsFormat: kind == "masters" ? 0 : Eliminator, type: kind == "masters" ? Masters : 0);

        // Assert
        result.FirstError.Code.ShouldBe("MatchPlaySync.IncompleteEarlierRound");
    }

    [Fact(DisplayName = "Each Masters match gets its side, round and number")]
    public Task Build_ShouldNumberMatches_ForMasters2023()
    {
        // Arrange
        var rows = LegacyMatchPlaySamples.Masters2023();

        // Act
        var definition = Build(rows, type: Masters);

        // Assert
        return Verify(definition.Matches
            .Select(m => $"{m.BracketSide?.Name} {m.Round}.{m.MatchNumber}: {string.Join(" v ", Legacy(m, rows).Order())}")
            .Order(StringComparer.Ordinal)
            .ToList());
    }

    private static List<LegacyMatchPlayRow> ReplaceBowler(List<LegacyMatchPlayRow> rows, int round, int from, int to)
        => [.. rows.Select(r => r.Round == round && r.BowlerId == from ? r with { BowlerId = to } : r)];

    private static LegacyMatchPlayRow Row(int id, int bowlerId, int round, int score, bool winner)
        => LegacyMatchPlayRowFactory.Create(id: id, bowlerId: bowlerId, round: round, score: score, winner: winner);

    private static List<LegacyMatchPlayRow> Bracket(int field)
    {
        var rows = new List<LegacyMatchPlayRow>();
        void Play(int round, int higher, int lower)
        {
            var winner = Math.Min(higher, lower);
            var loser = Math.Max(higher, lower);
            rows.Add(Row(rows.Count + 1, winner, round, 220, true));
            rows.Add(Row(rows.Count + 1, loser, round, 180, false));
        }

        if (BracketLayout.HasPlayIns(field))
        {
            foreach (var (higher, lower) in BracketLayout.OpeningPairs(field))
            {
                Play(field, higher, lower);
            }
        }

        // In the first full round each slot holds its seed, a play-in's winner being its higher seed.
        for (var round = BracketLayout.FirstFullRound(field); round >= 2; round /= 2)
        {
            foreach (var pair in BracketLayout.SeedOrder(round).Chunk(2))
            {
                Play(round, pair[0], pair[1]);
            }
        }

        return rows;
    }

    private static List<LegacyMatchPlayRow> EliminatorRows(int field)
    {
        var rows = new List<LegacyMatchPlayRow>();
        foreach (var round in BracketLayout.Rounds(field))
        {
            var bowlers = BracketLayout.BowlersInRound(round, field);
            // Play-ins are the lowest seeds; every later round is the top seeds still in.
            var first = round == field && BracketLayout.HasPlayIns(field) ? BracketLayout.ByeCount(field) + 1 : 1;
            for (var i = 0; i < bowlers; i++)
            {
                var winner = i < bowlers / 2;
                rows.Add(Row(rows.Count + 1, first + i, round, winner ? 220 : 180, winner));
            }
        }

        return rows;
    }

    private static ErrorOr.ErrorOr<LegacyMatchPlayBuild> TryBuild(
        IReadOnlyList<LegacyMatchPlayRow> rows, int finalsFormat = 0, int type = 0)
        => LegacyMatchPlayBuilder.Build(
            LegacyMatchPlayHeaderRowFactory.Create(singlesTournamentType: type, finalsFormat: finalsFormat),
            rows,
            rows.Select(r => r.BowlerId).Distinct().ToDictionary(id => id, _ => BowlerId.New()));

    private static MatchPlayDefinition Build(IReadOnlyList<LegacyMatchPlayRow> rows, int finalsFormat = 0, int type = 0)
    {
        var bowlerIds = rows.Select(r => r.BowlerId).Distinct().ToDictionary(id => id, IdFor);
        var result = LegacyMatchPlayBuilder.Build(
            LegacyMatchPlayHeaderRowFactory.Create(singlesTournamentType: type, finalsFormat: finalsFormat), rows, bowlerIds);

        result.IsError.ShouldBeFalse(result.IsError ? result.FirstError.Code : null);

        return result.Value.Definition.ShouldNotBeNull();
    }

    // One website id per Software id, so results from two builds can be compared.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, BowlerId> WebsiteIds = new();

    private static BowlerId IdFor(int legacyId) => WebsiteIds.GetOrAdd(legacyId, _ => BowlerId.New());

    private static IEnumerable<int> Legacy(MatchDefinition match, IReadOnlyList<LegacyMatchPlayRow> rows)
    {
        var legacy = rows.Select(r => r.BowlerId).Distinct().ToDictionary(IdFor, id => id);

        return match.Competitors.Select(c => legacy[c.BowlerId]);
    }

    private static Dictionary<int, int?> Seeds(MatchPlayDefinition definition, IReadOnlyList<LegacyMatchPlayRow> rows)
    {
        var legacy = rows.Select(r => r.BowlerId).Distinct().ToDictionary(IdFor, id => id);

        return definition.Finalists.ToDictionary(f => legacy[f.BowlerId], f => f.Seed);
    }
}