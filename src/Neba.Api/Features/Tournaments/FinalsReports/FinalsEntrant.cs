using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>A finalist as the reports know them, or a spot a roll-off has still to fill.</summary>
/// <param name="Bowler">Null for a roll-off.</param>
/// <param name="Seed">Null when match play holds no seed.</param>
/// <param name="Name">Null for a roll-off.</param>
/// <param name="RollOff">Those rolling off for this spot.</param>
internal sealed record FinalsEntrant(Ulid? Bowler, int? Seed, Name? Name, IReadOnlyList<Name>? RollOff = null)
{
    /// <summary>
    /// The field in seed order before match play has come over: the calculated seeds. Once the play-in is saved, it
    /// holds its own seeds, and the byes are the calculated finalists who are not in it.
    /// </summary>
    public static IReadOnlyList<FinalsEntrant> Seeded(FinalsCutReading reading, FinalsMatchPlay matchPlay)
    {
        ArgumentNullException.ThrowIfNull(reading);
        ArgumentNullException.ThrowIfNull(matchPlay);

        var playedIn = matchPlay.State == FinalsMatchPlayState.PlayInOnly
            ? matchPlay.Finalists.Select(f => f.BowlerId).ToHashSet()
            : [];

        var calculated = reading.Cut.Seeds
            .Where(seed => seed.CompetitorId is not { } id || !playedIn.Contains(id))
            .OrderBy(seed => seed.Number)
            .Select(seed => seed.CompetitorId is { } id
                ? new FinalsEntrant(id, seed.Number, reading.Names[id])
                : new FinalsEntrant(
                    null,
                    seed.Number,
                    null,
                    [.. seed.RollOff!.Bowlers.Where(bowler => !playedIn.Contains(bowler)).Select(b => reading.Names[b])]))
            .ToList();

        if (matchPlay.State != FinalsMatchPlayState.PlayInOnly)
        {
            return calculated;
        }

        var byes = calculated.Take(BracketLayout.ByeCount(matchPlay.FieldSize))
            .Select((entrant, index) => entrant with { Seed = index + 1 });

        return
        [
            .. byes,
            .. matchPlay.Finalists
                .Select(f => new FinalsEntrant(f.BowlerId, f.Seed, f.Name))
                .OrderBy(entrant => entrant.Seed),
        ];
    }
}
