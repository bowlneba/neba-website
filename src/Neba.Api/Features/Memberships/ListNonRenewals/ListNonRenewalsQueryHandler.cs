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
        var tournaments = await reader.ReadTournamentCountsAsync(query.Year - 1, cancellationToken);
        if (tournaments is null)
        {
            return new PagedResult<NonRenewalDto>([], 0);
        }

        var rows = await reader.ReadAsync(
            MembershipYearReader.YearlyTypes, query.Year - 1, query.Year, cancellationToken);
        var renewed = rows.Where(row => row.Year == query.Year).Select(row => row.BowlerId).ToHashSet();

        var candidates = rows
            .Where(row => row.Year == query.Year - 1)
            .Select(row => row.BowlerId)
            .Distinct()
            .Where(id => !renewed.Contains(id) && tournaments.GetValueOrDefault(id) >= MinimumTournaments)
            .ToArray();

        var bowlers = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => candidates.Contains(bowler.Id) && !bowler.IsDeceased)
            .Select(bowler => new { bowler.Id, bowler.Name })
            .ToListAsync(cancellationToken);

        var items = bowlers
            .OrderByDescending(bowler => tournaments[bowler.Id])
            .ThenBy(bowler => bowler.Name.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(bowler => bowler.Name.FirstName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(bowler => bowler.Id.Value.ToString(), StringComparer.Ordinal)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(bowler => new NonRenewalDto
            {
                BowlerId = bowler.Id,
                Name = bowler.Name,
                Tournaments = tournaments[bowler.Id]
            });

        return new PagedResult<NonRenewalDto>([.. items], bowlers.Count);
    }
}
