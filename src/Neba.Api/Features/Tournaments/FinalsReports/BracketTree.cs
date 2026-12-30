using System.Numerics;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>One side of a match. No entrant means the bowler is still to come from an earlier match.</summary>
internal sealed record BracketPlace(FinalsEntrant? Entrant = null, FinalsMatchCompetitor? Result = null, bool Tied = false);

/// <summary>A match that is played; a bye is not one.</summary>
/// <param name="Number">Its number within the round, from 1.</param>
/// <param name="Position">Where it sits in the round, from 0 at the top, counting byes.</param>
/// <param name="Top">The first line of the pair.</param>
/// <param name="Bottom">The second.</param>
internal sealed record BracketTreeMatch(int Number, int Position, BracketPlace Top, BracketPlace Bottom)
{
    public bool RollOffMissing => (Top.Tied && Top.Result?.TieBreakerScore is null)
        || (Bottom.Tied && Bottom.Result?.TieBreakerScore is null);
}

/// <summary>The matches of one round.</summary>
/// <param name="Bowlers">How many are left when the round starts, which names it.</param>
/// <param name="Matches">Top to bottom.</param>
internal sealed record BracketTreeRound(int Bowlers, IReadOnlyList<BracketTreeMatch> Matches);

/// <summary>A match play bracket with whatever is known of it, shared by the bracket and the recap sheets.</summary>
/// <param name="FieldSize">How many finalists.</param>
/// <param name="Rounds">The first played round first.</param>
/// <param name="Byes">Those who start in the second round, by their position in the first.</param>
/// <param name="Champion">Null until the final is bowled.</param>
internal sealed record BracketTree(
    int FieldSize,
    IReadOnlyList<BracketTreeRound> Rounds,
    IReadOnlyDictionary<int, FinalsEntrant> Byes,
    FinalsEntrant? Champion)
{
    /// <summary>Builds the bracket from match play, and from the cut until match play has come over.</summary>
    /// <param name="reading">The calculated cut; not needed once match play has come over.</param>
    /// <param name="matchPlay">What has come over.</param>
    public static BracketTree From(FinalsCutReading? reading, FinalsMatchPlay matchPlay)
    {
        ArgumentNullException.ThrowIfNull(matchPlay);

        var comeOver = matchPlay.State == FinalsMatchPlayState.ComeOver;
        IReadOnlyList<FinalsEntrant> entrants = comeOver
            ? [.. matchPlay.Finalists.Select(f => new FinalsEntrant(f.BowlerId, f.Seed, f.Name))]
            : FinalsEntrant.Seeded(reading ?? throw new ArgumentNullException(nameof(reading)), matchPlay);
        var field = matchPlay.State == FinalsMatchPlayState.None ? entrants.Count : matchPlay.FieldSize;

        return new Builder(Math.Max(field, 2), entrants, matchPlay.Matches).Build();
    }

    private sealed class Builder(int field, IReadOnlyList<FinalsEntrant> entrants, IReadOnlyList<FinalsMatch> matches)
    {
        private readonly int _field = field;
        private readonly int _size = (int)BitOperations.RoundUpToPowerOf2((uint)field);
        private readonly IReadOnlyList<FinalsMatch> _matches = matches;

        private readonly Dictionary<Ulid, FinalsEntrant> _byBowler =
            entrants.Where(e => e.Bowler is not null).ToDictionary(e => e.Bowler!.Value);

        private readonly Dictionary<int, FinalsEntrant> _bySeed = entrants.Where(e => e.Seed is not null)
            .GroupBy(e => e.Seed!.Value)
            .ToDictionary(seed => seed.Key, seed => seed.First());

        // The opening round's positions that are played; the others are byes.
        private readonly List<int> _opening = [];
        private readonly Dictionary<int, FinalsEntrant> _byes = [];

        public BracketTree Build()
        {
            var rounds = new List<BracketTreeRound>();

            // The entrants standing in each line of the round being built.
            var lines = OpeningLines();

            while (lines.Length > 1)
            {
                var round = rounds.Count;

                if (round == 1)
                {
                    PlaceByes(lines, _byes);
                }

                var (played, next) = Play(round, lines);
                rounds.Add(played);
                lines = next;
            }

            return new(_field, rounds, _byes, lines[0]);
        }

        private FinalsEntrant?[] OpeningLines()
        {
            var lines = new FinalsEntrant?[_size];
            var order = BracketLayout.SeedOrder(_size);

            for (var position = 0; position < _size / 2; position++)
            {
                var (top, bottom) = (order[2 * position], order[(2 * position) + 1]);

                if (bottom <= _field)
                {
                    _opening.Add(position);
                    lines[2 * position] = _bySeed.GetValueOrDefault(top);
                    lines[(2 * position) + 1] = _bySeed.GetValueOrDefault(bottom);
                }
                else if (_bySeed.TryGetValue(top, out var entrant))
                {
                    _byes[position] = entrant;
                }
            }

            return lines;
        }

        // One round's matches, and who stands in each line of the next.
        private (BracketTreeRound Round, FinalsEntrant?[] Next) Play(int round, FinalsEntrant?[] lines)
        {
            var code = round == 0 ? _field : _size >> round;
            var next = new FinalsEntrant?[lines.Length / 2];
            var bowled = new List<BracketTreeMatch>();

            for (var position = 0; position < next.Length; position++)
            {
                // Only the opening round skips positions, and it numbers the matches it does play.
                if (round == 0 && !_opening.Contains(position))
                {
                    next[position] = _byes.GetValueOrDefault(position);
                    continue;
                }

                var number = round == 0 ? _opening.IndexOf(position) + 1 : position + 1;
                var saved = _matches.FirstOrDefault(m => m.Round == code && m.MatchNumber == number);
                var (top, bottom) = Sides(lines[2 * position], lines[(2 * position) + 1], saved);

                bowled.Add(new(number, position, top, bottom));

                next[position] = Winner(top) ?? Winner(bottom);
            }

            return (new(code, bowled), next);
        }

        private static FinalsEntrant? Winner(BracketPlace place) => place.Result?.Won == true ? place.Entrant : null;

        // A bye is already standing in its second round line; match play, once saved, says which of the two it is.
        private static void PlaceByes(FinalsEntrant?[] lines, Dictionary<int, FinalsEntrant> byes)
        {
            foreach (var (position, bye) in byes)
            {
                lines[position] ??= bye;
            }
        }

        private (BracketPlace Top, BracketPlace Bottom) Sides(
            FinalsEntrant? top, FinalsEntrant? bottom, FinalsMatch? saved)
        {
            if (saved is null)
            {
                return (new(top), new(bottom));
            }

            var waiting = saved.Competitors.ToList();
            var tied = saved.Tied;
            var first = Take(waiting, top);
            var second = Take(waiting, bottom);

            // Whoever matched neither line takes the free one.
            first ??= TakeNext(waiting);
            second ??= TakeNext(waiting);

            return (Place(top, first, tied), Place(bottom, second, tied));
        }

        private static FinalsMatchCompetitor? Take(List<FinalsMatchCompetitor> waiting, FinalsEntrant? entrant)
        {
            var found = waiting.Find(c => c.BowlerId == entrant?.Bowler);

            if (found is not null)
            {
                waiting.Remove(found);
            }

            return found;
        }

        private static FinalsMatchCompetitor? TakeNext(List<FinalsMatchCompetitor> waiting)
        {
            if (waiting.Count == 0)
            {
                return null;
            }

            var next = waiting[0];
            waiting.RemoveAt(0);

            return next;
        }

        private BracketPlace Place(
            FinalsEntrant? standing, FinalsMatchCompetitor? result, IReadOnlySet<Ulid> tied)
            => result is null
                ? new(standing)
                : new(_byBowler.GetValueOrDefault(result.BowlerId), result, tied.Contains(result.BowlerId));
    }
}