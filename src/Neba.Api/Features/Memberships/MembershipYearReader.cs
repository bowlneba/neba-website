using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.Memberships;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Seasons.Domain;

namespace Neba.Api.Features.Memberships;

/// <summary>One membership, with the membership year it ends in.</summary>
internal sealed record YearlyMembershipRow(BowlerId BowlerId, DateOnly StartDate, int Year);

/// <summary>Reads the rows the membership dashboard counts.</summary>
internal sealed class MembershipYearReader(AppDbContext appDbContext)
{
    /// <summary>The types that make a bowler a member for a year.</summary>
    public static readonly IReadOnlyCollection<MembershipType> YearlyTypes =
        [.. MembershipType.List.Where(type => type.Kind == MembershipKind.Yearly)];

    /// <summary>Memberships of <paramref name="types"/> that end in a year from first through last.</summary>
    public async Task<IReadOnlyList<YearlyMembershipRow>> ReadAsync(
        IReadOnlyCollection<MembershipType> types, int firstYear, int lastYear, CancellationToken cancellationToken)
    {
        var from = new DateOnly(firstYear, 1, 1);
        var through = new DateOnly(lastYear, 12, 31);

        var rows = await appDbContext.Bowlers.AsNoTracking()
            .SelectMany(bowler => bowler.Memberships, (bowler, membership) => new
            {
                bowler.Id,
                membership.Type,
                membership.StartDate,
                membership.EndDate
            })
            .Where(row => row.EndDate >= from && row.EndDate <= through && types.Contains(row.Type))
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new YearlyMembershipRow(row.Id, row.StartDate, row.EndDate.Year))];
    }

    /// <summary>The first membership year with a yearly membership, or null when there is none.</summary>
    public async Task<int?> ReadEarliestYearAsync(CancellationToken cancellationToken)
    {
        var earliest = await appDbContext.Bowlers.AsNoTracking()
            .SelectMany(bowler => bowler.Memberships)
            .Where(membership => YearlyTypes.Contains(membership.Type))
            .MinAsync(membership => (DateOnly?)membership.EndDate, cancellationToken);

        return earliest?.Year;
    }

    /// <summary>The years among <paramref name="years"/> whose season has statistics.</summary>
    public async Task<IReadOnlySet<int>> ReadYearsWithStatisticsAsync(
        IReadOnlyCollection<int> years, CancellationToken cancellationToken)
    {
        var seasons = await ReadSeasonsAsync(cancellationToken);
        var withStatistics = await appDbContext.BowlerSeasonStats.AsNoTracking()
            .Select(stats => stats.SeasonId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return years
            .Where(year => MembershipSeason.For(seasons, year) is { } id && withStatistics.Contains(id))
            .ToHashSet();
    }

    /// <summary>
    /// All tournaments each bowler bowled in the year's season (never the stats-eligible count).
    /// Null when the year has no season, or the season no statistics.
    /// </summary>
    public async Task<IReadOnlyDictionary<BowlerId, int>?> ReadTournamentCountsAsync(
        int year, CancellationToken cancellationToken)
    {
        if (await ReadSeasonIdAsync(year, cancellationToken) is not { } seasonId)
        {
            return null;
        }

        var counts = await appDbContext.BowlerSeasonStats.AsNoTracking()
            .Where(stats => stats.SeasonId == seasonId)
            .Select(stats => new { stats.BowlerId, stats.TotalTournaments })
            .ToDictionaryAsync(row => row.BowlerId, row => row.TotalTournaments, cancellationToken);

        return counts.Count == 0 ? null : counts;
    }

    /// <summary>The season a membership year maps to, or null when the year has none.</summary>
    public async Task<SeasonId?> ReadSeasonIdAsync(int year, CancellationToken cancellationToken)
        => MembershipSeason.For(await ReadSeasonsAsync(cancellationToken), year);

    private async Task<IReadOnlyCollection<(SeasonId Id, DateOnly StartDate, DateOnly EndDate)>> ReadSeasonsAsync(
        CancellationToken cancellationToken)
    {
        var seasons = await appDbContext.Seasons.AsNoTracking()
            .Select(season => new { season.Id, season.StartDate, season.EndDate })
            .ToListAsync(cancellationToken);

        return [.. seasons.Select(season => (season.Id, season.StartDate, season.EndDate))];
    }
}