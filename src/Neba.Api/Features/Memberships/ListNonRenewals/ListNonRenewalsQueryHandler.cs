using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Memberships.ListNonRenewals;

internal sealed class ListNonRenewalsQueryHandler(MembershipYearReader reader, AppDbContext appDbContext)
    : IQueryHandler<ListNonRenewalsQuery, PagedResult<NonRenewalDto>>
{
    private const int MinimumTournaments = 3;

    public async Task<PagedResult<NonRenewalDto>> HandleAsync(
        ListNonRenewalsQuery query, CancellationToken cancellationToken)
    {
        if (await reader.ReadSeasonIdAsync(query.Year - 1, cancellationToken) is not { } seasonId)
        {
            return new PagedResult<NonRenewalDto>([], 0);
        }

        var types = MembershipYearReader.YearlyTypes;
        var priorFrom = new DateOnly(query.Year - 1, 1, 1);
        var priorThrough = new DateOnly(query.Year - 1, 12, 31);
        var yearStart = new DateOnly(query.Year, 1, 1);
        var yearEnd = new DateOnly(query.Year, 12, 31);

        // Filtered, sorted and paged in the database.
        var candidates =
            from bowler in appDbContext.Bowlers.AsNoTracking()
            join stats in appDbContext.BowlerSeasonStats.AsNoTracking() on bowler.Id equals stats.BowlerId
            where stats.SeasonId == seasonId
                && stats.TotalTournaments >= MinimumTournaments
                && !bowler.IsDeceased
                && bowler.Memberships.Any(membership =>
                    types.Contains(membership.Type) && membership.EndDate >= priorFrom && membership.EndDate <= priorThrough)
                && !bowler.Memberships.Any(membership =>
                    types.Contains(membership.Type) && membership.EndDate >= yearStart && membership.EndDate <= yearEnd)
            select new { bowler.Id, bowler.Name, stats.TotalTournaments };

        var total = await candidates.CountAsync(cancellationToken);

        // EF translates only ToLower() to SQL lower(); the database, not the app culture, folds the case.
#pragma warning disable CA1304, CA1311, CA1862
        var page = await candidates
            .OrderByDescending(row => row.TotalTournaments)
            .ThenBy(row => row.Name.LastName.ToLower())
            .ThenBy(row => row.Name.FirstName.ToLower())
            .ThenBy(row => row.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
#pragma warning restore CA1304, CA1311, CA1862

        return new PagedResult<NonRenewalDto>(
            [.. page.Select(row => new NonRenewalDto
            {
                BowlerId = row.Id,
                Name = row.Name,
                Tournaments = row.TotalTournaments
            })],
            total);
    }
}
