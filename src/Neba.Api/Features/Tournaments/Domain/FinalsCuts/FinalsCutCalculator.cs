using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.Api.Features.Tournaments.Domain.FinalsCuts;

/// <summary>
/// Works out who makes the finals. The rules are in docs/plans/cut-sheet-and-bracket.md, "Cut rules". Squad cuts come
/// from the squad standings and are not redone here.
/// </summary>
internal static class FinalsCutCalculator
{
    private const int BracketCap = 64;
    private const int OutsideLookingIn = 5;

    private static readonly int[] FieldSteps = [4, 6, 8, 12, 16, 24, 32, 40, 48, 56, 64];

    public static FinalsCut Calculate(FinalsCutRules rules, FinalsCutField field)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(field);

        var run = new Run(rules, field);
        run.HoldSpots();
        run.AssignPools();
        run.RankBowlers();
        run.FillFinals();
        run.Seed();
        run.PayCashers();

        return run.Result();
    }

    private sealed record Ranked(Ulid Id, int Total, int[] Games, int NameIndex);

    // Total, then high game, then the next highest games, then name.
    private static readonly Comparer<Ranked> ScoreOrder = Comparer<Ranked>.Create((x, y) =>
    {
        var byTotal = y.Total.CompareTo(x.Total);
        if (byTotal != 0)
        {
            return byTotal;
        }

        var byGames = y.Games.AsSpan().SequenceCompareTo(x.Games.AsSpan());
        return byGames != 0 ? byGames : x.NameIndex.CompareTo(y.NameIndex);
    });

    private sealed class Pool(int ratio)
    {
        public int Ratio { get; } = ratio;
        public int Entries { get; set; }
        public int Spots { get; set; }

        /// <summary>Spots nobody has taken yet.</summary>
        public int Open { get; set; }

        public List<FinalsPoolBowler> Bowlers { get; } = [];
        public List<int> CountedIn { get; } = [];
        public Dictionary<int, int> TakenIn { get; } = [];
    }

    private sealed class Run
    {
        private readonly FinalsCutRules _rules;
        private readonly FinalsCutField _field;
        private readonly List<FinalsCutSquad> _squads;
        private readonly Dictionary<Ulid, int> _nameIndex;
        private readonly List<Pool> _pools;
        private readonly Dictionary<Ulid, int> _poolOf = [];
        private readonly HashSet<Ulid> _unknown = [];
        private readonly HashSet<Ulid> _qualified = [];
        private readonly Dictionary<Ulid, Ranked> _best = [];
        private readonly HashSet<Ulid> _in = [];
        private readonly List<FinalsRollOff> _rollOffs = [];
        private readonly List<Ranked> _atLarge = [];
        private readonly List<FinalsSeed> _seeds = [];
        private readonly List<Ranked> _cashers = [];

        private List<Ranked> _order = [];
        private int _entries;
        private int _held;
        private int? _fieldSize;
        private int _atLargeSpots;
        private int? _atLargeCut;
        private int? _lineWithoutSideCuts;
        private int _finalistCount;

        public Run(FinalsCutRules rules, FinalsCutField field)
        {
            _rules = rules;
            _field = field;
            _squads = [.. field.Squads.Where(squad => squad.Entries.Count > 0)];
            _nameIndex = field.NameOrder.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
            _pools = [.. field.PoolRatios.Select(ratio => new Pool(ratio))];
        }

        private bool IsProjected => _squads.Exists(squad => !IsScored(squad.Standings));

        private bool TakesAtLargeSpots => _rules.SideCuts == FinalsSideCutMethod.TakeAtLargeSpots;

        private static bool IsScored(SquadStandings standings)
            => standings.Finished.Count > 0 && !standings.IsPartlyImported;

        private int SquadSpots(int entries) => Math.Max((int)decimal.Floor(entries / _field.SquadCutRatio), 1);

        public void HoldSpots()
        {
            _entries = _squads.Sum(squad => squad.Entries.Count);
            _held = _squads.Where(s => !IsScored(s.Standings)).Sum(s => SquadSpots(s.Entries.Count));
        }

        public void AssignPools()
        {
            // Each entry with the pools that passed it on for having no spot.
            var open = _squads.SelectMany(squad => squad.Entries)
                .Select(entry => (Entry: entry, PassedBy: new List<int>()))
                .ToList();

            for (var index = 0; index < _pools.Count; index++)
            {
                var pool = _pools[index];
                var unknown = open.Where(x => x.Entry.PoolFits[index] is null).ToList();
                unknown.ForEach(x => _unknown.Add(x.Entry.CompetitorId));
                open = [.. open.Except(unknown)];

                var fits = open.Where(x => x.Entry.PoolFits[index] == true).ToList();
                pool.Entries = fits.Count;
                pool.Spots = fits.Count / pool.Ratio;

                if (pool.Spots == 0)
                {
                    fits.ForEach(x => x.PassedBy.Add(index));
                    continue;
                }

                foreach (var (entry, passedBy) in fits)
                {
                    if (!_poolOf.TryGetValue(entry.CompetitorId, out var current) || index < current)
                    {
                        _poolOf[entry.CompetitorId] = index;
                    }

                    foreach (var from in passedBy)
                    {
                        pool.TakenIn[from] = pool.TakenIn.GetValueOrDefault(from) + 1;
                        if (!_pools[from].CountedIn.Contains(index))
                        {
                            _pools[from].CountedIn.Add(index);
                        }
                    }
                }

                open = [.. open.Except(fits)];
            }
        }

        public void RankBowlers()
        {
            foreach (var standing in _squads.Where(s => IsScored(s.Standings)).SelectMany(s => s.Standings.Finished))
            {
                var ranked = new Ranked(
                    standing.CompetitorId,
                    standing.Total,
                    [.. standing.Games.Select(game => game.Score).OrderDescending()],
                    _nameIndex[standing.CompetitorId]);

                if (!_best.TryGetValue(ranked.Id, out var other) || ScoreOrder.Compare(ranked, other) < 0)
                {
                    _best[ranked.Id] = ranked;
                }

                if (standing.Advances)
                {
                    _qualified.Add(standing.CompetitorId);
                }
            }

            _order = [.. _best.Values.Order(ScoreOrder)];
            _in.UnionWith(_qualified);
        }

        private int? PoolOf(Ulid id) => _poolOf.TryGetValue(id, out var pool) ? pool : null;

        private bool HasOpenPool(Ulid id) => PoolOf(id) is { } pool && _pools[pool].Open > 0;

        public void FillFinals()
        {
            // Bowlers who made a squad cut fill side cut spots first.
            for (var index = 0; index < _pools.Count; index++)
            {
                var pool = _pools[index];
                pool.Bowlers.AddRange(_order
                    .Where(r => _qualified.Contains(r.Id) && PoolOf(r.Id) == index)
                    .Take(pool.Spots)
                    .Select(r => new FinalsPoolBowler(r.Id, r.Total, FinalsPoolMark.Squad)));
                pool.Open = pool.Spots - pool.Bowlers.Count;
            }

            if (_field.FinalsRatio is { } ratio)
            {
                _fieldSize = CountField(ratio);
                FillAtLarge(_fieldSize.Value);
            }

            FillSidePools();
        }

        private int CountField(decimal ratio)
        {
            var exact = _entries / ratio;
            var size = _rules.Field == FinalsFieldMethod.RoundedDown
                ? (int)decimal.Floor(exact)
                : FieldSteps.FirstOrDefault(step => step >= exact, BracketCap);

            return Math.Max(size, _rules.MinimumField);
        }

        private void FillAtLarge(int fieldSize)
        {
            var rest = _order.Where(r => !_qualified.Contains(r.Id)).ToList();
            var free = fieldSize - _qualified.Count - _held;

            if (TakesAtLargeSpots)
            {
                if (rest.Count > 0)
                {
                    _lineWithoutSideCuts = rest[Math.Clamp(free, 1, rest.Count) - 1].Total;
                }

                // Side cut bowlers who missed the squad cut take at large spots.
                free -= _pools.Select((pool, index) => Math.Min(pool.Open, rest.Count(r => PoolOf(r.Id) == index))).Sum();
            }

            _atLargeSpots = Math.Max(free, 1);
            var remaining = _atLargeSpots;

            foreach (var tied in rest.GroupBy(r => r.Total))
            {
                if (remaining == 0)
                {
                    break;
                }

                remaining = TakeScore([.. tied], remaining);
            }

            if (_atLarge.Count > 0)
            {
                _atLargeCut ??= _atLarge[^1].Total;
            }
        }

        // Places everyone on one score, and returns the at large spots left.
        private int TakeScore(List<Ranked> tied, int remaining)
        {
            var poolSpots = _pools
                .Select((pool, index) => Math.Min(pool.Open, tied.Count(r => PoolOf(r.Id) == index)))
                .Sum();

            // From 2027, at large is filled first, and those in it count toward their side cut.
            if (!TakesAtLargeSpots && tied.Count <= remaining)
            {
                tied.ForEach(TakeAtLarge);
                return remaining - tied.Count;
            }

            if (tied.Count <= remaining + poolSpots)
            {
                foreach (var bowler in tied)
                {
                    if (HasOpenPool(bowler.Id))
                    {
                        TakePoolSpot(bowler);
                    }
                    else
                    {
                        TakeAtLarge(bowler);
                        remaining--;
                    }
                }

                return remaining;
            }

            RollOffAtLarge(tied, remaining);
            return 0;
        }

        private void RollOffAtLarge(List<Ranked> tied, int remaining)
        {
            // A side cut whose tied bowlers all fit its open spots takes them, and they leave the tie.
            var fitting = _pools
                .Select((pool, index) => (pool, index))
                .Where(x => tied.Count(r => PoolOf(r.Id) == x.index) <= x.pool.Open)
                .Select(x => x.index)
                .ToHashSet();

            var rolling = new List<Ranked>();
            foreach (var bowler in tied)
            {
                if (PoolOf(bowler.Id) is { } pool && fitting.Contains(pool))
                {
                    TakePoolSpot(bowler);
                }
                else
                {
                    rolling.Add(bowler);
                }
            }

            var minimums = new List<FinalsPoolMinimum>();
            for (var index = 0; index < _pools.Count; index++)
            {
                if (_pools[index].Open > 0 && rolling.Exists(r => PoolOf(r.Id) == index))
                {
                    minimums.Add(new(index, _pools[index].Open));
                    _pools[index].Open = 0;
                }
            }

            _rollOffs.Add(new(
                FinalsRollOffKind.AtLarge, null, rolling[0].Total, [.. rolling.Select(r => r.Id)],
                remaining + minimums.Sum(m => m.Count), minimums));
            _atLargeCut = rolling[0].Total;
        }

        private void TakeAtLarge(Ranked bowler)
        {
            _in.Add(bowler.Id);
            _atLarge.Add(bowler);

            if (HasOpenPool(bowler.Id))
            {
                AddToPool(bowler, FinalsPoolMark.AtLarge);
            }
        }

        private void TakePoolSpot(Ranked bowler)
        {
            _in.Add(bowler.Id);
            var alsoAtLarge = TakesAtLargeSpots && bowler.Total >= _lineWithoutSideCuts;
            AddToPool(bowler, alsoAtLarge ? FinalsPoolMark.AtLarge : FinalsPoolMark.SideCutOnly);
        }

        private void AddToPool(Ranked bowler, FinalsPoolMark mark)
        {
            var pool = _pools[_poolOf[bowler.Id]];
            pool.Bowlers.Add(new(bowler.Id, bowler.Total, mark));
            pool.Open--;
        }

        // The side cut spots still open below the at large line.
        private void FillSidePools()
        {
            var rolling = _rollOffs.SelectMany(r => r.Bowlers).ToHashSet();

            for (var index = 0; index < _pools.Count; index++)
            {
                var pool = _pools[index];
                var waiting = _order
                    .Where(r => PoolOf(r.Id) == index && !_in.Contains(r.Id) && !rolling.Contains(r.Id))
                    .GroupBy(r => r.Total);

                foreach (var group in waiting)
                {
                    if (pool.Open == 0)
                    {
                        break;
                    }

                    var tied = group.ToList();
                    if (tied.Count <= pool.Open)
                    {
                        tied.ForEach(TakePoolSpot);
                        continue;
                    }

                    _rollOffs.Add(new(
                        FinalsRollOffKind.SideCut, index, group.Key, [.. tied.Select(r => r.Id)], pool.Open, []));
                    pool.Open = 0;
                }
            }
        }

        // A spot in the finals order: one bowler, or the spots of one roll-off.
        private sealed record Seat(Ranked? Bowler, FinalsRollOff? RollOff)
        {
            public int Total => Bowler?.Total ?? RollOff!.Total;
            public int Count => RollOff?.Spots ?? 1;
        }

        public void Seed()
        {
            var projected = IsProjected;

            // Each squad's first in score order leads it. Nobody moves up for a bowler who leads two.
            var leaders = projected
                ? []
                : _squads.Select(s => s.Standings.Finished[0].CompetitorId).ToHashSet();

            var sure = _order.Where(r => _in.Contains(r.Id)).ToList();
            var others = sure.Where(r => !leaders.Contains(r.Id)).Select(r => new Seat(r, null))
                .Concat(_rollOffs.Select(r => new Seat(null, r)))
                .OrderByDescending(seat => seat.Total)
                .ThenBy(seat => seat.RollOff is null ? 0 : 1)
                .ToList();

            var seats = sure.Where(r => leaders.Contains(r.Id)).Select(r => new Seat(r, null))
                .Concat(others)
                .ToList();

            var cap = Math.Max(BracketCap - _held, 0);
            var total = seats.Sum(seat => seat.Count);

            if (total > cap)
            {
                seats = CutToBracket(seats, leaders, cap);
            }

            _finalistCount = seats.Sum(seat => seat.Count) + _held;

            if (projected)
            {
                return;
            }

            foreach (var seat in seats)
            {
                for (var spot = 0; spot < seat.Count; spot++)
                {
                    _seeds.Add(new(_seeds.Count + 1, seat.Bowler?.Id, seat.RollOff));
                }
            }
        }

        // Seeds past the bracket cash. A tie across the last seed is rolled off.
        private List<Seat> CutToBracket(List<Seat> seats, HashSet<Ulid> leaders, int cap)
        {
            var kept = new List<Seat>();
            var taken = 0;
            var next = 0;

            while (next < seats.Count && taken + seats[next].Count <= cap)
            {
                taken += seats[next].Count;
                kept.Add(seats[next]);
                next++;
            }

            var first = seats[next];
            bool Tied(Seat seat) => seat.Total == first.Total && (seat.Bowler is null || !leaders.Contains(seat.Bowler.Id));
            var splits = taken < cap || (kept.Count > 0 && Tied(kept[^1]));
            var dropped = seats[next..];

            if (splits)
            {
                var tied = kept.Where(Tied).Concat(seats[next..].Where(Tied)).ToList();
                kept.RemoveAll(Tied);
                dropped = [.. seats[next..].Where(seat => !Tied(seat))];

                var bowlers = tied
                    .SelectMany(seat => seat.RollOff?.Bowlers ?? [seat.Bowler!.Id])
                    .ToList();
                var spots = cap - kept.Sum(seat => seat.Count);
                var rollOff = new FinalsRollOff(
                    FinalsRollOffKind.LastSeed, null, first.Total, bowlers, spots, [], bowlers.Count - spots);

                _rollOffs.RemoveAll(existing => tied.Exists(seat => seat.RollOff == existing));
                _rollOffs.Add(rollOff);
                kept.Add(new(null, rollOff));
            }

            _cashers.AddRange(dropped.Where(seat => seat.Bowler is not null).Select(seat => seat.Bowler!));

            return kept;
        }

        public void PayCashers()
        {
            if (!TakesAtLargeSpots || _field.FinalsRatio is not { } ratio)
            {
                return;
            }

            var spots = Math.Max((int)decimal.Floor((_entries - (BracketCap * ratio)) / ratio), 0);

            // One more for each side cut bowler who took an at large spot's place from below the line.
            spots += _pools.SelectMany(pool => pool.Bowlers).Count(b => b.Mark == FinalsPoolMark.SideCutOnly);
            spots += _rollOffs
                .Where(r => r.Kind == FinalsRollOffKind.SideCut && r.Total < _lineWithoutSideCuts)
                .Sum(r => r.Spots);

            // Those who lose a roll-off are the next best scores, so they take cash spots first.
            for (var index = 0; index < _rollOffs.Count; index++)
            {
                var rollOff = _rollOffs[index];
                if (rollOff.Kind == FinalsRollOffKind.LastSeed)
                {
                    continue;
                }

                var cashing = Math.Min(spots, rollOff.Bowlers.Count - rollOff.Spots);
                spots -= cashing;
                _rollOffs[index] = rollOff with { OthersCashing = cashing };
            }

            // Held by reference in the seeds, so point them at the updated roll-offs.
            for (var index = 0; index < _seeds.Count; index++)
            {
                if (_seeds[index].RollOff is { } old)
                {
                    var updated = _rollOffs.Find(r => r.Bowlers == old.Bowlers);
                    _seeds[index] = _seeds[index] with { RollOff = updated };
                }
            }

            var spoken = _rollOffs.SelectMany(r => r.Bowlers).Concat(_cashers.Select(c => c.Id)).ToHashSet();

            foreach (var group in _order.Where(r => !_in.Contains(r.Id) && !spoken.Contains(r.Id)).GroupBy(r => r.Total))
            {
                if (spots <= 0)
                {
                    break;
                }

                // Everyone tied at the last cash spot cashes.
                var tied = group.ToList();
                _cashers.AddRange(tied);
                spots -= tied.Count;
            }
        }

        public FinalsCut Result()
        {
            var entries = _squads.SelectMany(squad => squad.Entries).ToList();
            var projected = IsProjected;

            var squads = _squads.ConvertAll(squad =>
            {
                var standings = squad.Standings;
                var scored = IsScored(standings);

                return new FinalsCutSquadResult(
                    standings.SquadId,
                    squad.Entries.Count,
                    SquadSpots(squad.Entries.Count),
                    scored ? standings.CutScore : null,
                    scored,
                    scored
                        ? [.. standings.Finished.Where(s => s.Advances)
                            .Select(s => new FinalsCutQualifier(s.CompetitorId, s.Total, s.AdvancedInSquadId))]
                        : []);
            });

            var pools = _pools.Select((pool, index) =>
            {
                var filled = pool.Bowlers.Select(b => b.Total)
                    .Concat(_rollOffs
                        .Where(r => r.Pool == index || r.Minimums.Any(m => m.Pool == index))
                        .Select(r => r.Total))
                    .ToList();

                return new FinalsCutPool(
                    pool.Entries,
                    pool.Spots,
                    filled.Count == 0 ? null : filled.Min(),
                    pool.Bowlers,
                    pool.CountedIn,
                    [.. pool.TakenIn.OrderBy(x => x.Key).Select(x => new FinalsPoolTransfer(x.Key, x.Value))]);
            }).ToList();

            var atLarge = _field.FinalsRatio is null
                ? null
                : new FinalsCutAtLarge(
                    _atLargeSpots, _atLargeCut, _lineWithoutSideCuts, [.. _atLarge.Select(ToBowler)]);

            var spoken = _rollOffs.SelectMany(r => r.Bowlers).Concat(_cashers.Select(c => c.Id)).ToHashSet();
            var outside = projected
                ? _order.Where(r => !_in.Contains(r.Id) && !spoken.Contains(r.Id)).Take(OutsideLookingIn).Select(ToBowler)
                : [];

            var unbowled = _squads
                .Where(squad => !IsScored(squad.Standings))
                .SelectMany(squad => squad.Entries.Select(e => (e.CompetitorId, squad.Standings.SquadId)))
                .GroupBy(x => x.CompetitorId)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<SquadId>)[.. g.Select(x => x.SquadId)]);

            return new FinalsCut(
                _entries,
                entries.Select(e => e.CompetitorId).Distinct().Count(),
                _fieldSize,
                _finalistCount,
                projected,
                squads,
                pools,
                atLarge,
                _rollOffs,
                [.. _cashers.Order(ScoreOrder).Select(ToBowler)],
                _seeds,
                [.. outside],
                _unknown.Count,
                entries.GroupBy(e => e.CompetitorId).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(),
                _best.ToDictionary(x => x.Key, x => x.Value.Total),
                unbowled);
        }

        private static FinalsCutBowler ToBowler(Ranked ranked) => new(ranked.Id, ranked.Total);
    }
}