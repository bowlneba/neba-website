using Neba.Api.Contracts.Memberships;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Memberships.GetFirstSeasonCounts;

internal sealed class GetFirstSeasonCountsQueryHandler(MembershipYearReader reader)
    : IQueryHandler<GetFirstSeasonCountsQuery, FirstSeasonCountsDto>
{
    private const int ReturnedAt = 2;

    public async Task<FirstSeasonCountsDto> HandleAsync(
        GetFirstSeasonCountsQuery query, CancellationToken cancellationToken)
    {
        var rows = await reader.ReadAsync([MembershipType.New], query.Year, query.Year, cancellationToken);
        var newMembers = rows.Select(row => row.BowlerId).Distinct().ToArray();
        var tournaments = await reader.ReadTournamentCountsAsync(query.Year, cancellationToken);

        return new FirstSeasonCountsDto
        {
            NewMembers = newMembers.Length,
            BowledTwoOrMore = tournaments is null
                ? null
                : newMembers.Count(id => tournaments.GetValueOrDefault(id) >= ReturnedAt)
        };
    }
}
