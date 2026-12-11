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
        var members = current.Where(member => member.Value <= asOf).Select(member => member.Key).ToArray();

        return new MemberCountsDto
        {
            AsOf = asOf,
            Total = current.Count == 0 ? null : members.Length,
            PriorTotalAtSameDate = prior.Count == 0 ? null : prior.Values.Count(start => start <= asOf.AddYears(-1)),
            Months = [.. MembershipYear.MonthStarts(query.Year).Select(month => new MemberMonthDto
            {
                MonthEnd = month.AddMonths(1).AddDays(-1),
                Count = current.Count == 0 ? null : MembershipYear.CountByMonth(current.Values, month, today),
                PriorCount = prior.Count == 0 ? null : MembershipYear.CountByMonth(prior.Values, month.AddYears(-1), today)
            })],
            States = current.Count == 0 ? [] : await CountStatesAsync(members, cancellationToken)
        };
    }

    // Once per bowler per year, from the earliest start among the types shown.
    private static Dictionary<BowlerId, DateOnly> FirstStarts(IReadOnlyList<YearlyMembershipRow> rows, int year)
        => rows.Where(row => row.Year == year)
            .GroupBy(row => row.BowlerId)
            .ToDictionary(group => group.Key, group => group.Min(row => row.StartDate));

    private async Task<IReadOnlyCollection<MemberStateDto>> CountStatesAsync(
        BowlerId[] members, CancellationToken cancellationToken)
    {
        var addresses = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => members.Contains(bowler.Id))
            .Select(bowler => new { bowler.Address })
            .ToListAsync(cancellationToken);

        var counts = addresses
            .Select(row => StateOf(row.Address))
            .CountBy(state => state)
            .ToDictionary();

        return [.. MemberStateValues.NewEngland
            .OrderByDescending(state => counts.GetValueOrDefault(state))
            .ThenBy(state => state, StringComparer.Ordinal)
            .Append(MemberStateValues.Other)
            .Append(MemberStateValues.Unknown)
            .Select(state => new MemberStateDto { State = state, Count = counts.GetValueOrDefault(state) })];
    }

    private static string StateOf(Address? address)
        => address switch
        {
            null => MemberStateValues.Unknown,
            _ when address.Country == Country.UnitedStates && MemberStateValues.NewEngland.Contains(address.Region)
                => address.Region,
            _ => MemberStateValues.Other
        };
}
