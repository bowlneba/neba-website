using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
namespace Neba.Api.Legacy.Tournaments;

// Definition null and not round robin: still being entered, save nothing.
internal sealed record LegacyMatchPlayBuild(MatchPlayDefinition? Definition, bool IsRoundRobin)
{
    public static LegacyMatchPlayBuild Wait { get; } = new(null, false);
    public static LegacyMatchPlayBuild RoundRobin { get; } = new(null, true);
}

internal static class LegacyMatchPlayBuilder
{
    private const int Masters = 6;
    private const int Eliminator = 1;
    private const int RoundRobinCode = 999;

    private sealed record Played(MatchBracketSide? Side, int Round, int Number, int Advancing, IReadOnlyList<LegacyMatchPlayRow> Rows)
    {
        public int Winner => Rows.Single(r => r.Winner).BowlerId;
        public int Loser => Rows.Single(r => !r.Winner).BowlerId;
    }

    private sealed record Plan(IReadOnlyList<Played> Matches, IReadOnlyDictionary<int, int> Seeds);

    private sealed record Node(int Code, MatchBracketSide Side, int Round, int Matches, int[] Feeders);

    // In an order where every feeder comes first.
    private static readonly Node[] MastersNodes =
    [
        new(101, MatchBracketSide.Winners, 1, 8, []),
        new(-101, MatchBracketSide.Losers, 1, 4, [101]),
        new(102, MatchBracketSide.Winners, 2, 4, [101]),
        new(-102, MatchBracketSide.Losers, 2, 4, [102, -101]),
        new(103, MatchBracketSide.Winners, 3, 2, [102]),
        new(-103, MatchBracketSide.Losers, 3, 2, [-102]),
        new(-104, MatchBracketSide.Losers, 4, 2, [103, -103]),
        new(104, MatchBracketSide.Winners, 4, 1, [103]),
        new(-105, MatchBracketSide.Losers, 5, 1, [-104]),
        new(-106, MatchBracketSide.Losers, 6, 1, [104, -105]),
        new(105, MatchBracketSide.Final, 1, 1, [104, -106]),
        new(107, MatchBracketSide.Losers, 7, 1, [105]),
    ];

    public static ErrorOr<LegacyMatchPlayBuild> Build(
        LegacyMatchPlayHeaderRow header, IReadOnlyList<LegacyMatchPlayRow> rows, IReadOnlyDictionary<int, BowlerId> bowlerIds)
    {
        if (rows.Count == 0)
        {
            return new LegacyMatchPlayBuild(MatchPlayDefinition.Empty, false);
        }

        // 0 comes from an old edit bug in the Software. It is never a round.
        if (rows.FirstOrDefault(r => r.Round == 0) is { } noRound)
        {
            return LegacyMatchPlayErrors.NoRound(noRound);
        }

        if (rows.Any(r => r.Round == RoundRobinCode))
        {
            return LegacyMatchPlayBuild.RoundRobin;
        }

        var seen = new HashSet<(int, int)>();
        foreach (var row in rows)
        {
            if (row.Games > 2) return LegacyMatchPlayErrors.TooManyGames(row);
            if (row.Score == 1 && row.Winner) return LegacyMatchPlayErrors.ForfeitWon(row);
            if (!seen.Add((row.BowlerId, row.Round))) return LegacyMatchPlayErrors.DuplicateRow(row);
        }

        var rounds = rows.GroupBy(r => r.Round)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<LegacyMatchPlayRow>)[.. g.OrderBy(r => r.Id)]);

        var plan = BuildPlan(header, rounds);

        if (plan.IsError)
        {
            return plan.Errors;
        }

        return plan.Value.Matches.Count == 0
            ? LegacyMatchPlayBuild.Wait
            : new LegacyMatchPlayBuild(ToDefinition(plan.Value, bowlerIds), false);
    }

    private static ErrorOr<Plan> BuildPlan(
        LegacyMatchPlayHeaderRow header, IReadOnlyDictionary<int, IReadOnlyList<LegacyMatchPlayRow>> rounds)
    {
        // Masters is double elimination whatever its finals format says.
        if (header.SinglesTournamentType == Masters)
        {
            return BuildMasters(rounds);
        }

        return header.FinalsFormat == Eliminator ? BuildEliminator(rounds) : BuildBracket(rounds);
    }

    private static ErrorOr<Plan> BuildBracket(IReadOnlyDictionary<int, IReadOnlyList<LegacyMatchPlayRow>> rounds)
    {
        var field = rounds.Keys.Max();
        if (!BracketLayout.IsSupportedFieldSize(field)) return LegacyMatchPlayErrors.UnknownRound(field);

        var expected = BracketLayout.Rounds(field);
        var unknown = rounds.Keys.Where(code => !expected.Contains(code)).ToList();
        if (unknown.Count > 0)
        {
            return LegacyMatchPlayErrors.UnknownRound(unknown[0]);
        }

        var lowest = rounds.Keys.Min();
        var matches = new List<Played>();
        var seeds = new Dictionary<int, int>();
        var previous = new List<Played>();

        foreach (var round in expected)
        {
            if (!rounds.TryGetValue(round, out var rows))
            {
                if (round > lowest) return LegacyMatchPlayErrors.IncompleteEarlierRound(round);
                break;
            }

            var bowlers = BracketLayout.BowlersInRound(round, field);
            if (rows.Count > bowlers) return LegacyMatchPlayErrors.TooManyRows(round);

            var isShort = rows.Count < bowlers;
            if (isShort && round != lowest) return LegacyMatchPlayErrors.IncompleteEarlierRound(round);

            var opening = round == field;
            var firstFull = !opening && BracketLayout.HasPlayIns(field) && round == BracketLayout.FirstFullRound(field);
            if (isShort && (opening || firstFull)) break;

            List<Played> current = [];
            if (opening)
            {
                var pairs = BracketLayout.OpeningPairs(field);
                for (var i = 0; i < pairs.Count; i++)
                {
                    current.Add(new Played(null, round, i + 1, 1, [rows[2 * i], rows[2 * i + 1]]));
                    seeds[rows[2 * i].BowlerId] = pairs[i].Higher;
                    seeds[rows[2 * i + 1].BowlerId] = pairs[i].Lower;
                }
            }
            else if (firstFull)
            {
                var slots = BracketLayout.SeedOrder(round);
                var playInSeeds = BracketLayout.OpeningPairs(field).Select(p => p.Higher).ToList();
                var playedIn = previous.SelectMany(m => m.Rows).Select(r => r.BowlerId).ToHashSet();

                for (var i = 0; i < rows.Count; i++)
                {
                    var playIn = playInSeeds.IndexOf(slots[i]);
                    if (playIn >= 0 ? rows[i].BowlerId != previous[playIn].Winner : playedIn.Contains(rows[i].BowlerId))
                    {
                        return LegacyMatchPlayErrors.UnexpectedBowler(rows[i]);
                    }

                    if (playIn < 0) seeds[rows[i].BowlerId] = slots[i];
                }

                current = [.. rows.Chunk(2).Select((pair, i) => new Played(null, round, i + 1, 1, pair))];
            }
            else
            {
                var winners = previous.Select(m => m.Winner).ToList();
                if (rows.FirstOrDefault(r => !winners.Contains(r.BowlerId)) is { } stray)
                {
                    return LegacyMatchPlayErrors.UnexpectedBowler(stray);
                }

                // The winners of matches 1 and 2 meet, then 3 and 4.
                for (var i = 0; i + 1 < winners.Count; i += 2)
                {
                    var pair = rows.Where(r => r.BowlerId == winners[i] || r.BowlerId == winners[i + 1]).ToList();
                    if (pair.Count == 2) current.Add(new Played(null, round, i / 2 + 1, 1, pair));
                }
            }

            foreach (var match in current)
            {
                if (CheckHeadToHead(match) is { } error) return error;
            }

            matches.AddRange(current);
            previous = current;
        }

        return new Plan(matches, seeds);
    }

    private static ErrorOr<Plan> BuildEliminator(IReadOnlyDictionary<int, IReadOnlyList<LegacyMatchPlayRow>> rounds)
    {
        var field = rounds.Keys.Max();
        if (!BracketLayout.IsSupportedFieldSize(field)) return LegacyMatchPlayErrors.UnknownRound(field);

        var expected = BracketLayout.Rounds(field);
        var unknown = rounds.Keys.Where(code => !expected.Contains(code)).ToList();
        if (unknown.Count > 0)
        {
            return LegacyMatchPlayErrors.UnknownRound(unknown[0]);
        }

        var lowest = rounds.Keys.Min();
        var matches = new List<Played>();
        HashSet<int>? advanced = null;

        foreach (var round in expected)
        {
            if (!rounds.TryGetValue(round, out var rows))
            {
                if (round > lowest) return LegacyMatchPlayErrors.IncompleteEarlierRound(round);
                break;
            }

            var bowlers = BracketLayout.BowlersInRound(round, field);
            if (rows.Count > bowlers) return LegacyMatchPlayErrors.TooManyRows(round);
            if (rows.Count < bowlers)
            {
                if (round != lowest) return LegacyMatchPlayErrors.IncompleteEarlierRound(round);
                break;
            }

            if (advanced is not null)
            {
                var byesDue = BracketLayout.HasPlayIns(field) && round == BracketLayout.FirstFullRound(field);
                var played = byesDue ? rounds[field].Select(r => r.BowlerId).ToHashSet() : null;
                var present = rows.Select(r => r.BowlerId).ToHashSet();

                var stray = rows.FirstOrDefault(r => !advanced.Contains(r.BowlerId) && (played is null || played.Contains(r.BowlerId)));
                if (stray is not null) return LegacyMatchPlayErrors.UnexpectedBowler(stray);
                if (!advanced.IsSubsetOf(present)) return LegacyMatchPlayErrors.WinnerCount(round);
            }

            if (rows.Count(r => r.Winner) * 2 != rows.Count) return LegacyMatchPlayErrors.WinnerCount(round);
            if (LowerScoreWon(rows)) return LegacyMatchPlayErrors.LowerScoreWon(round);

            matches.Add(new Played(null, round, 1, rows.Count / 2, rows));
            advanced = [.. rows.Where(r => r.Winner).Select(r => r.BowlerId)];
        }

        return new Plan(matches, new Dictionary<int, int>());
    }

    private static ErrorOr<Plan> BuildMasters(IReadOnlyDictionary<int, IReadOnlyList<LegacyMatchPlayRow>> rounds)
    {
        var unknown = rounds.Keys.Where(code => !MastersNodes.Any(n => n.Code == code)).ToList();
        if (unknown.Count > 0)
        {
            return LegacyMatchPlayErrors.UnknownRound(unknown[0]);
        }

        var complete = new Dictionary<int, List<Played>>();

        foreach (var node in MastersNodes)
        {
            if (!rounds.TryGetValue(node.Code, out var rows)) continue;

            if (node.Feeders.FirstOrDefault(f => !complete.ContainsKey(f)) is var missing and not 0)
            {
                return LegacyMatchPlayErrors.IncompleteEarlierRound(missing);
            }

            if (rows.Count > node.Matches * 2) return LegacyMatchPlayErrors.TooManyRows(node.Code);

            // Pairing is by id, so a short round cannot be paired. A later round that needs it fails above.
            if (rows.Count < node.Matches * 2) continue;

            if (node.Code == 107 && complete[105][0].Winner == complete[104][0].Winner)
            {
                return LegacyMatchPlayErrors.SecondFinalNotDue;
            }

            var current = new List<Played>();
            foreach (var (pair, index) in rows.Chunk(2).Select((pair, index) => (pair, index)))
            {
                var number = MastersMatchNumber(node, pair, index, complete);
                if (number is null) return LegacyMatchPlayErrors.UnexpectedBowler(pair[0]);

                var match = new Played(node.Side, node.Round, number.Value, 1, pair);
                if (CheckHeadToHead(match) is { } error) return error;

                current.Add(match);
            }

            complete[node.Code] = [.. current.OrderBy(m => m.Number)];
        }

        return new Plan([.. complete.Values.SelectMany(m => m)], new Dictionary<int, int>());
    }

    // Null when these two cannot meet here.
    private static int? MastersMatchNumber(
        Node node, LegacyMatchPlayRow[] pair, int index, IReadOnlyDictionary<int, List<Played>> complete)
    {
        var ids = pair.Select(r => r.BowlerId).ToHashSet();

        int? FromConsecutive(IReadOnlyList<int> entrants)
        {
            for (var i = 0; i + 1 < entrants.Count; i += 2)
            {
                if (ids.SetEquals([entrants[i], entrants[i + 1]])) return i / 2 + 1;
            }

            return null;
        }

        // Even losers rounds: one dropped winners loser and one losers winner. Which meets which is not assumed.
        int? OneEach(int winnersCode, int losersCode)
        {
            var dropped = complete[winnersCode].Select(m => m.Loser).ToHashSet();
            var stayed = complete[losersCode].Select(m => m.Winner).ToHashSet();
            return ids.Count(dropped.Contains) == 1 && ids.Count(stayed.Contains) == 1 ? index + 1 : null;
        }

        return node.Code switch
        {
            101 => index + 1,
            102 or 103 or 104 => FromConsecutive([.. complete[node.Feeders[0]].Select(m => m.Winner)]),
            -101 => FromConsecutive([.. complete[101].Select(m => m.Loser)]),
            -103 or -105 => FromConsecutive([.. complete[node.Feeders[0]].Select(m => m.Winner)]),
            -102 or -104 or -106 => OneEach(node.Feeders[0], node.Feeders[1]),
            105 => ids.SetEquals([complete[104][0].Winner, complete[-106][0].Winner]) ? 1 : null,
            _ => ids.SetEquals(complete[105][0].Rows.Select(r => r.BowlerId)) ? 1 : null,
        };
    }

    private static Error? CheckHeadToHead(Played match)
    {
        var round = match.Rows[0].Round;

        if (match.Rows.Count(r => r.Winner) != 1)
        {
            return LegacyMatchPlayErrors.WinnerCount(round);
        }

        return LowerScoreWon(match.Rows) ? LegacyMatchPlayErrors.LowerScoreWon(round) : null;
    }

    // Ties pass (roll-offs). Forfeits (1) and missing scores (0) are left out.
    private static bool LowerScoreWon(IReadOnlyList<LegacyMatchPlayRow> rows)
    {
        var scored = rows.Where(r => r.Score > 1).ToList();
        var winners = scored.Where(r => r.Winner).ToList();

        return winners.Count > 0 && scored.Any(r => !r.Winner && r.Score > winners.Min(w => w.Score));
    }

    private static MatchPlayDefinition ToDefinition(Plan plan, IReadOnlyDictionary<int, BowlerId> bowlerIds)
    {
        var finalists = plan.Matches.SelectMany(m => m.Rows).Select(r => r.BowlerId).Distinct()
            .Select(id => new TournamentFinalistDefinition(
                bowlerIds[id], plan.Seeds.TryGetValue(id, out var seed) ? seed : null))
            .ToList();

        var matches = plan.Matches
            .Select(m => new MatchDefinition(m.Side, (short)m.Round, (short)m.Number, (short)m.Advancing,
                [.. m.Rows.Select(r => new MatchCompetitorDefinition(
                    bowlerIds[r.BowlerId], r.Winner, r.Score == 1, null, Scores(r, bowlerIds[r.BowlerId])))]))
            .ToList();

        return new MatchPlayDefinition(finalists, matches);
    }

    // 0 is no score and 1 is a forfeit; both rules exist only here.
    private static IReadOnlyList<MatchGameScoreDefinition> Scores(LegacyMatchPlayRow row, BowlerId bowlerId)
    {
        if (row.Score <= 1)
        {
            return [];
        }

        return row.Games == 2
            ? [new(1, bowlerId, row.HighGame), new(2, bowlerId, row.Score - row.HighGame)]
            : [new(1, bowlerId, row.Score)];
    }
}