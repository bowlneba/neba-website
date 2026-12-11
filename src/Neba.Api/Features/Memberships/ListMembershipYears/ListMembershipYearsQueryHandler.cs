using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Memberships.ListMembershipYears;

internal sealed class ListMembershipYearsQueryHandler(MembershipYearReader reader, TimeProvider timeProvider)
    : IQueryHandler<ListMembershipYearsQuery, IReadOnlyCollection<MembershipYearDto>>
{
    public async Task<IReadOnlyCollection<MembershipYearDto>> HandleAsync(
        ListMembershipYearsQuery query, CancellationToken cancellationToken)
    {
        var today = MembershipYear.Today(timeProvider.GetUtcNow());
        var latest = Math.Min(MembershipYear.LatestSelectable(today), MembershipYearBounds.MaxYear);
        var earliest = Math.Clamp(
            await reader.ReadEarliestYearAsync(cancellationToken) ?? today.Year, MembershipYearBounds.MinYear, today.Year);
        int[] years = [.. Enumerable.Range(earliest, latest - earliest + 1).Reverse()];
        var withStatistics = await reader.ReadYearsWithStatisticsAsync(years, cancellationToken);

        return [.. years.Select(year => new MembershipYearDto
        {
            Year = year,
            IsCurrent = year == today.Year,
            HasSeasonStatistics = withStatistics.Contains(year)
        })];
    }
}