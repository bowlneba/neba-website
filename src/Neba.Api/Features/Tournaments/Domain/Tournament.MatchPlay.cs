using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

public sealed partial class Tournament
{
    private readonly List<TournamentFinalist> _finalists = [];
    /// <summary>The finals field.</summary>
    public IReadOnlyCollection<TournamentFinalist> Finalists => _finalists.AsReadOnly();

    private readonly List<Match> _matches = [];
    /// <summary>The finals matches.</summary>
    public IReadOnlyCollection<Match> Matches => _matches.AsReadOnly();

    // Changes nothing. Returns the definition with the kept seeds, forfeit reasons and tie breaker scores filled in.
    internal ErrorOr<MatchPlayDefinition> CheckMatchPlay(MatchPlayDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (TournamentType.TeamSize > 1)
        {
            return MatchPlayErrors.NotSingles;
        }

        var bowlers = new HashSet<BowlerId>();
        var seeds = new HashSet<int>();
        var checkedFinalists = CheckFinalists(definition.Finalists, bowlers, seeds);
        if (checkedFinalists.IsError)
        {
            return checkedFinalists.Errors;
        }

        var checkedMatches = CheckMatches(definition.Matches, bowlers);
        if (checkedMatches.IsError)
        {
            return checkedMatches.Errors;
        }

        var matches = CarryForfeitReasons(definition.Matches);
        if (matches.IsError)
        {
            return matches.Errors;
        }

        // A seed the sync cannot work out is kept, unless this definition gives it to someone else.
        var kept = _finalists.ToDictionary(f => f.BowlerId, f => f.Seed);
        var finalists = definition.Finalists
            .Select(f => f.Seed is null && kept.GetValueOrDefault(f.BowlerId) is { } old && !seeds.Contains(old)
                ? f with { Seed = old }
                : f)
            .ToList();

        return new MatchPlayDefinition(finalists, CarryTieBreakerScores(matches.Value));
    }

    // Removes up to maxRows competitor, score and match rows, so one save stays small. 0 when nothing is left.
    internal int RemoveMatchPlayRows(int maxRows)
    {
        var removed = 0;
        foreach (var match in _matches.ToList())
        {
            foreach (var competitor in match.Competitors.ToList())
            {
                var rows = 1 + competitor.Scores.Count;
                if (removed > 0 && removed + rows > maxRows)
                {
                    return removed;
                }

                match.RemoveCompetitor(competitor);
                removed += rows;
            }

            if (removed >= maxRows)
            {
                return removed;
            }

            _matches.Remove(match);
            removed++;
        }

        return removed;
    }

    // Call after the matches are gone, saving after each call until it returns 0. Changed seeds are cleared
    // before PutFinalist sets them, so a swap does not hit the unique index.
    internal int PrepareFinalists(MatchPlayDefinition definition, int limit)
    {
        var seeds = definition.Finalists.ToDictionary(f => f.BowlerId, f => f.Seed);

        var gone = _finalists.Where(f => !seeds.ContainsKey(f.BowlerId)).Take(limit).ToList();
        foreach (var finalist in gone)
        {
            _finalists.Remove(finalist);
        }

        var cleared = _finalists
            .Where(f => seeds.ContainsKey(f.BowlerId) && f.Seed is not null && f.Seed != seeds[f.BowlerId])
            .Take(limit - gone.Count)
            .ToList();
        foreach (var finalist in cleared)
        {
            _ = finalist.SetSeed(null);
        }

        return gone.Count + cleared.Count;
    }

    internal ErrorOr<Success> PutFinalist(TournamentFinalistDefinition definition)
    {
        var existing = _finalists.Find(f => f.BowlerId == definition.BowlerId);
        if (existing is not null)
        {
            var updated = existing.SetSeed(definition.Seed);
            return updated.IsError ? updated.Errors : Result.Success;
        }

        var created = TournamentFinalist.Create(definition.BowlerId, definition.Seed);
        if (created.IsError)
        {
            return created.Errors;
        }

        _finalists.Add(created.Value);
        return Result.Success;
    }

    internal ErrorOr<MatchId> AddMatch(MatchDefinition definition)
    {
        var created = Match.Create(definition.BracketSide, definition.Round, definition.MatchNumber, definition.AdvancingCount);
        if (created.IsError)
        {
            return created.Errors;
        }

        _matches.Add(created.Value);
        return created.Value.Id;
    }

    // Returns the number of rows added.
    internal ErrorOr<int> AddMatchCompetitor(MatchId matchId, MatchCompetitorDefinition definition)
    {
        var match = _matches.Single(m => m.Id == matchId);
        var finalist = _finalists.Single(f => f.BowlerId == definition.BowlerId);

        var created = MatchCompetitor.Create(
            finalist.Id, definition.Won, definition.Forfeited, definition.ForfeitReason, definition.Scores, definition.TieBreakerScore);
        if (created.IsError)
        {
            return created.Errors;
        }

        var added = match.AddCompetitor(created.Value);
        return added.IsError ? added.Errors : 1 + definition.Scores.Count;
    }

    // Fills the bowlers and seeds it sees.
    private static ErrorOr<Success> CheckFinalists(
        IReadOnlyList<TournamentFinalistDefinition> finalists, HashSet<BowlerId> bowlers, HashSet<int> seeds)
    {
        foreach (var finalist in finalists)
        {
            var created = TournamentFinalist.Create(finalist.BowlerId, finalist.Seed);
            if (created.IsError)
            {
                return created.Errors;
            }

            if (!bowlers.Add(finalist.BowlerId))
            {
                return MatchPlayErrors.FinalistDuplicated(finalist.BowlerId);
            }

            if (finalist.Seed is { } seed && !seeds.Add(seed))
            {
                return MatchPlayErrors.SeedDuplicated(seed);
            }
        }

        return Result.Success;
    }

    private static ErrorOr<Success> CheckMatches(IReadOnlyList<MatchDefinition> matches, HashSet<BowlerId> finalists)
    {
        var identities = new HashSet<(MatchBracketSide?, short, short)>();
        foreach (var match in matches)
        {
            var checkedMatch = CheckMatch(match, finalists);
            if (checkedMatch.IsError)
            {
                return checkedMatch.Errors;
            }

            if (!identities.Add((match.BracketSide, match.Round, match.MatchNumber)))
            {
                return MatchPlayErrors.MatchDuplicated(match.Round, match.MatchNumber);
            }
        }

        return Result.Success;
    }

    private static ErrorOr<Success> CheckMatch(MatchDefinition match, HashSet<BowlerId> finalists)
    {
        var created = Match.Create(match.BracketSide, match.Round, match.MatchNumber, match.AdvancingCount);
        if (created.IsError)
        {
            return created.Errors;
        }

        if (match.Competitors.Any(c => !finalists.Contains(c.BowlerId)))
        {
            return MatchPlayErrors.CompetitorNotFinalist(match.Round, match.MatchNumber);
        }

        if (match.Competitors.Select(c => c.BowlerId).Distinct().Count() != match.Competitors.Count)
        {
            return MatchPlayErrors.CompetitorDuplicated(match.Round, match.MatchNumber);
        }

        if (match.AdvancingCount > match.Competitors.Count || match.Competitors.Count(c => c.Won) > match.AdvancingCount)
        {
            return MatchPlayErrors.AdvancingInvalid(match.Round, match.MatchNumber);
        }

        foreach (var competitor in match.Competitors)
        {
            var row = MatchCompetitor.Create(
                TournamentFinalistId.New(), competitor.Won, competitor.Forfeited, competitor.ForfeitReason, competitor.Scores,
                competitor.TieBreakerScore);
            if (row.IsError)
            {
                return row.Errors;
            }
        }

        return Result.Success;
    }

    // Carried by bowler, bracket side and round.
    private ErrorOr<IReadOnlyList<MatchDefinition>> CarryForfeitReasons(IReadOnlyList<MatchDefinition> incoming)
    {
        var bowlerIds = _finalists.ToDictionary(f => f.Id, f => f.BowlerId);
        var matches = incoming.ToList();

        foreach (var match in _matches)
        {
            foreach (var old in match.Competitors.Where(c => c.ForfeitReason is not null))
            {
                var bowlerId = bowlerIds[old.TournamentFinalistId];
                var index = matches.FindIndex(m => m.BracketSide == match.BracketSide && m.Round == match.Round
                    && m.Competitors.Any(c => c.BowlerId == bowlerId && c.Forfeited));
                if (index < 0)
                {
                    return MatchPlayErrors.ForfeitReasonDropped(bowlerId, match.Round);
                }

                matches[index] = matches[index] with
                {
                    Competitors = [.. matches[index].Competitors.Select(c => c.BowlerId == bowlerId
                        ? c with { ForfeitReason = c.ForfeitReason ?? old.ForfeitReason }
                        : c)]
                };
            }
        }

        return matches;
    }

    // Kept while the same bowlers are tied on the same side and round; otherwise dropped.
    private IReadOnlyList<MatchDefinition> CarryTieBreakerScores(IReadOnlyList<MatchDefinition> incoming)
    {
        var stored = StoredMatches().ToList();

        return
        [
            .. incoming.Select(match =>
            {
                var tied = MatchTie.Find(match.Competitors);
                if (FindStoredTie(stored, match, tied) is not { } old)
                {
                    return match;
                }

                var scores = old.Competitors.ToDictionary(c => c.BowlerId, c => c.TieBreakerScore);

                return match with
                {
                    Competitors = [.. match.Competitors.Select(c => tied.Contains(c.BowlerId)
                        ? c with { TieBreakerScore = c.TieBreakerScore ?? scores[c.BowlerId] }
                        : c)]
                };
            })
        ];
    }

    private static MatchDefinition? FindStoredTie(List<MatchDefinition> stored, MatchDefinition match, HashSet<BowlerId> tied)
        => tied.Count == 0
            ? null
            : stored.Find(s => s.BracketSide == match.BracketSide && s.Round == match.Round
                && MatchTie.Find(s.Competitors).SetEquals(tied));

    // Call before the stored matches are removed. Ties that lack a score and were not stored already.
    internal IReadOnlyList<TiedMatch> FindNewTies(MatchPlayDefinition target)
    {
        var stored = StoredMatches().ToList();

        return
        [
            .. from match in target.Matches
               let tied = MatchTie.Find(match.Competitors)
               where match.Competitors.Any(c => tied.Contains(c.BowlerId) && c.TieBreakerScore is null)
                   && FindStoredTie(stored, match, tied) is null
               select new TiedMatch(match.BracketSide?.Value, match.Round, [.. tied])
        ];
    }

    // The stored match, if it still has this tie and still lacks a score.
    internal MatchDefinition? FindUnscoredTie(TiedMatch tie)
        => StoredMatches().FirstOrDefault(match =>
        {
            var tied = MatchTie.Find(match.Competitors);

            return match.BracketSide?.Value == tie.BracketSide && match.Round == tie.Round
                && tied.SetEquals(tie.BowlerIds)
                && match.Competitors.Any(c => tied.Contains(c.BowlerId) && c.TieBreakerScore is null);
        });

    private IEnumerable<MatchDefinition> StoredMatches()
    {
        var bowlerIds = _finalists.ToDictionary(f => f.Id, f => f.BowlerId);

        return _matches.Select(m => new MatchDefinition(
            m.BracketSide, m.Round, m.MatchNumber, m.AdvancingCount,
            [.. m.Competitors.Select(c => new MatchCompetitorDefinition(
                bowlerIds[c.TournamentFinalistId], c.Won, c.Forfeited, c.ForfeitReason,
                [.. c.Scores.Select(s => new MatchGameScoreDefinition(s.GameNumber, s.BowlerId, s.Score))],
                c.TieBreakerScore))]));
    }
}
