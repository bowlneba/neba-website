using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

/// <summary>
/// Loads the NEBA titles of many bowlers at once, for the team eligibility rules. Reads the same two sources as
/// the bowler titles query: historical champions, and first places in title-eligible recorded tournaments.
/// </summary>
internal sealed class BowlerTitlesReader(AppDbContext appDbContext)
{
    public async Task<ILookup<BowlerId, NebaTitle>> LoadAsync(
        IReadOnlyCollection<BowlerId> bowlerIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(bowlerIds);

        if (bowlerIds.Count == 0)
        {
            return Enumerable.Empty<(BowlerId, NebaTitle)>().ToLookup(row => row.Item1, row => row.Item2);
        }

        var ids = bowlerIds.ToArray();

        var historical = await appDbContext.HistoricalTournamentChampions
            .AsNoTracking()
            .Where(champion => ids.Contains(champion.Bowler.Id))
            .Select(champion => new { BowlerId = champion.Bowler.Id, champion.Tournament.StartDate, champion.Tournament.EndDate })
            .ToListAsync(cancellationToken);

        // Same filter as the bowler titles query: only title-eligible tournaments count.
        var recorded = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.TitleEligible)
            .SelectMany(tournament => tournament.Results
                .Where(result => result.Place == 1 && ids.Contains(result.Bowler.Id))
                .Select(result => new { BowlerId = result.Bowler.Id, tournament.StartDate, tournament.EndDate }))
            .ToListAsync(cancellationToken);

        return historical.Concat(recorded)
            .ToLookup(row => row.BowlerId, row => new NebaTitle(row.StartDate, row.EndDate));
    }

    /// <summary>Who won a title that ended in [from, before).</summary>
    public async Task<IReadOnlySet<BowlerId>> LoadWinnersAsync(
        DateOnly? from, DateOnly before, CancellationToken cancellationToken)
    {
        var since = from ?? DateOnly.MinValue;

        var historical = await appDbContext.HistoricalTournamentChampions
            .AsNoTracking()
            .Where(c => c.Tournament.EndDate >= since && c.Tournament.EndDate < before)
            .Select(c => c.Bowler.Id)
            .ToListAsync(cancellationToken);

        var recorded = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.TitleEligible && t.EndDate >= since && t.EndDate < before)
            .SelectMany(t => t.Results.Where(r => r.Place == 1).Select(r => r.Bowler.Id))
            .ToListAsync(cancellationToken);

        return historical.Concat(recorded).ToHashSet();
    }

    /// <summary>The first title each bowler won in [from, before).</summary>
    public async Task<IReadOnlyDictionary<BowlerId, HeldEntry>> LoadHeldEntriesAsync(
        IReadOnlyCollection<BowlerId> bowlerIds, DateOnly? from, DateOnly before, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(bowlerIds);

        var ids = bowlerIds.ToArray();
        var since = from ?? DateOnly.MinValue;

        var historical = await appDbContext.HistoricalTournamentChampions
            .AsNoTracking()
            .Where(c => ids.Contains(c.Bowler.Id) && c.Tournament.EndDate >= since && c.Tournament.EndDate < before)
            .Select(c => new { BowlerId = c.Bowler.Id, c.Tournament.Name, c.Tournament.EndDate })
            .ToListAsync(cancellationToken);

        var recorded = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.TitleEligible && t.EndDate >= since && t.EndDate < before)
            .SelectMany(t => t.Results
                .Where(r => r.Place == 1 && ids.Contains(r.Bowler.Id))
                .Select(r => new { BowlerId = r.Bowler.Id, t.Name, t.EndDate }))
            .ToListAsync(cancellationToken);

        return historical.Concat(recorded)
            .GroupBy(row => row.BowlerId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(row => row.EndDate)
                    .Select(row => new HeldEntry(row.BowlerId, row.Name, row.EndDate))
                    .First());
    }
}

/// <summary>The title that holds a bowler's Tournament of Champions entry.</summary>
internal sealed record HeldEntry(BowlerId BowlerId, string TournamentName, DateOnly EndDate);
