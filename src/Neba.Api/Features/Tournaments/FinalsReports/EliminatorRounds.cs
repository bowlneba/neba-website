using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>One round.</summary>
/// <param name="Name">"Round 1", and so on, then "Final".</param>
/// <param name="Code">How many are left when it starts.</param>
/// <param name="Bowlers">How many bowl it.</param>
/// <param name="IsSaved">Whether match play has it.</param>
/// <param name="Places">
/// Those in it: in score order once saved, otherwise those known to be in it, in seed order. Each has an entrant.
/// </param>
internal sealed record EliminatorRound(
    string Name, int Code, int Bowlers, bool IsSaved, IReadOnlyList<BracketPlace> Places)
{
    public int Advancing => Bowlers / 2;
}

/// <summary>An eliminator with whatever is known of it, shared by the eliminator report and the recap sheets.</summary>
/// <param name="Rounds">In the order bowled.</param>
/// <param name="Byes">Those who skip the first round.</param>
/// <param name="Order">Where each bowler stands in seed order.</param>
internal sealed record EliminatorRounds(
    IReadOnlyList<EliminatorRound> Rounds,
    IReadOnlyList<FinalsEntrant> Byes,
    IReadOnlyDictionary<Ulid, int> Order)
{
    public static EliminatorRounds From(FinalsCutReading? reading, FinalsMatchPlay matchPlay)
    {
        ArgumentNullException.ThrowIfNull(matchPlay);

        var entrants = matchPlay.State == FinalsMatchPlayState.ComeOver
            ? InSeedOrder(reading, matchPlay)
            : FinalsEntrant.Seeded(reading ?? throw new ArgumentNullException(nameof(reading)), matchPlay);
        var field = Math.Max(matchPlay.State == FinalsMatchPlayState.None ? entrants.Count : matchPlay.FieldSize, 2);

        var order = entrants.Select((entrant, index) => (entrant, index))
            .Where(x => x.entrant.Bowler is not null)
            .ToDictionary(x => x.entrant.Bowler!.Value, x => x.index);
        var codes = BracketLayout.Rounds(field);
        var byeCount = BracketLayout.HasPlayIns(field) ? field - BracketLayout.BowlersInRound(field, field) : 0;
        var byes = FindByes(entrants, matchPlay.Matches.FirstOrDefault(m => m.Round == field), byeCount);

        var rounds = new List<EliminatorRound>();
        List<FinalsEntrant> advanced = [];

        for (var i = 0; i < codes.Count; i++)
        {
            var code = codes[i];
            var name = i < codes.Count - 1 ? "Round " + ReportText.Number(i + 1) : "Final";
            var bowlers = BracketLayout.BowlersInRound(code, field);
            var saved = matchPlay.Matches.FirstOrDefault(m => m.Round == code);

            if (saved is null)
            {
                // The byes join in the second round; the first is bowled by everyone else.
                IReadOnlyList<FinalsEntrant> joining = i == 1 ? byes : [];
                var known = i == 0
                    ? entrants.Skip(byeCount)
                    : advanced.Concat(joining).OrderBy(e => Position(e, order));

                rounds.Add(new(name, code, bowlers, false, [.. known.Select(e => new BracketPlace(e))]));
                advanced = [];
                continue;
            }

            var places = Places(saved, entrants, order);
            rounds.Add(new(name, code, bowlers, true, places));
            advanced = [.. places.Where(p => p.Result!.Won).Select(p => p.Entrant!)];
        }

        return new(rounds, byes, order);
    }

    private static IReadOnlyList<FinalsEntrant> FindByes(
        IReadOnlyList<FinalsEntrant> entrants, FinalsMatch? first, int byeCount)
        => first is null
            ? [.. entrants.Take(byeCount)]
            : [.. entrants.Where(e => !first.Competitors.Any(c => c.BowlerId == e.Bowler))];

    // A saved round in score order.
    private static List<BracketPlace> Places(
        FinalsMatch saved, IReadOnlyList<FinalsEntrant> entrants, Dictionary<Ulid, int> order)
    {
        var tied = saved.Tied;

        return
        [
            .. saved.Competitors
                .OrderByDescending(c => c.Won)
                .ThenByDescending(c => c.Total ?? -1)
                .ThenByDescending(c => c.TieBreakerScore ?? -1)
                .ThenBy(c => order.GetValueOrDefault(c.BowlerId, int.MaxValue))
                .Select(c => new BracketPlace(
                    order.TryGetValue(c.BowlerId, out var at) ? entrants[at] : null, c, tied.Contains(c.BowlerId)))
                .Where(place => place.Entrant is not null)
        ];
    }

    private static int Position(FinalsEntrant entrant, Dictionary<Ulid, int> order)
        => entrant.Bowler is { } bowler ? order[bowler] : int.MaxValue;

    // An eliminator's seeds can be blank: those bowlers go by calculated seed, then by name.
    private static IReadOnlyList<FinalsEntrant> InSeedOrder(FinalsCutReading? reading, FinalsMatchPlay matchPlay)
    {
        var calculated = (reading?.Cut.Seeds ?? [])
            .Where(seed => seed.CompetitorId is not null)
            .GroupBy(seed => seed.CompetitorId!.Value)
            .ToDictionary(seed => seed.Key, seed => seed.First().Number);

        return
        [
            .. matchPlay.Finalists
                .OrderBy(f => f.Seed ?? calculated.GetValueOrDefault(f.BowlerId, int.MaxValue))
                .ThenBy(f => f.Name.LastName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(f => f.Name.FirstName, StringComparer.OrdinalIgnoreCase)
                .Select(f => new FinalsEntrant(f.BowlerId, f.Seed, f.Name))
        ];
    }
}