using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Memberships.GetMemberCounts;

internal sealed class GetMemberCountsQueryHandler(
    MembershipYearReader reader, AppDbContext appDbContext, TimeProvider timeProvider)
    : IQueryHandler<GetMemberCountsQuery, MemberCountsDto>
{
    public async Task<MemberCountsDto> HandleAsync(GetMemberCountsQuery query, CancellationToken cancellationToken)
    {
        var today = MembershipYear.Today(timeProvider.GetUtcNow());
        var asOf = MembershipYear.AsOf(query.Year, today);
        var types = MembershipYearReader.YearlyTypes
            .Where(type => !query.ExcludedTypes.Contains(type.Value))
            .ToArray();

        var rows = await reader.ReadAsync(types, query.Year - 1, query.Year, cancellationToken);
        var current = FirstStarts(rows, query.Year);
        var prior = FirstStarts(rows, query.Year - 1);
        var total = current.Count(member => member.Value <= asOf);

        return new MemberCountsDto
        {
            AsOf = asOf,
            Total = current.Count == 0 ? null : total,
            PriorTotalAtSameDate = prior.Count == 0 ? null : prior.Values.Count(start => start <= asOf.AddYears(-1)),
            Months = [.. MembershipYear.MonthStarts(query.Year).Select(month => new MemberMonthDto
            {
                MonthEnd = month.AddMonths(1).AddDays(-1),
                Count = current.Count == 0 ? null : MembershipYear.CountByMonth(current.Values, month, today),
                PriorCount = prior.Count == 0 ? null : MembershipYear.CountByMonth(prior.Values, month.AddYears(-1), today.AddYears(-1))
            })],
            States = current.Count == 0 ? [] : await CountStatesAsync(types, query.Year, asOf, cancellationToken)
        };
    }

    // Once per bowler per year, from the earliest start among the types shown.
    private static Dictionary<BowlerId, DateOnly> FirstStarts(IReadOnlyList<YearlyMembershipRow> rows, int year)
        => rows.Where(row => row.Year == year)
            .GroupBy(row => row.BowlerId)
            .ToDictionary(group => group.Key, group => group.Min(row => row.StartDate));

    // Counted in the database: one row per state, not one per member.
    private async Task<IReadOnlyCollection<MemberStateDto>> CountStatesAsync(
        MembershipType[] types, int year, DateOnly asOf, CancellationToken cancellationToken)
    {
        var from = new DateOnly(year, 1, 1);
        var through = new DateOnly(year, 12, 31);

        var rows = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => bowler.Memberships.Any(membership =>
                types.Contains(membership.Type)
                && membership.EndDate >= from && membership.EndDate <= through
                && membership.StartDate <= asOf))
            .GroupBy(bowler => bowler.Address == null
                ? MemberStateValues.Unknown
                : bowler.Address.Country == Country.UnitedStates && MemberStateValues.NewEngland.Contains(bowler.Address.Region)
                    ? bowler.Address.Region
                    : MemberStateValues.Other)
            .Select(group => new { State = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var counts = rows.ToDictionary(row => row.State, row => row.Count);

        return [.. MemberStateValues.NewEngland
            .OrderByDescending(state => counts.GetValueOrDefault(state))
            .ThenBy(state => state, StringComparer.Ordinal)
            .Append(MemberStateValues.Other)
            .Append(MemberStateValues.Unknown)
            .Select(state => new MemberStateDto { State = state, Count = counts.GetValueOrDefault(state) })];
    }
}
