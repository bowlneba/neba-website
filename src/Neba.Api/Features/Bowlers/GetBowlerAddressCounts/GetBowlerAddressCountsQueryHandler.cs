using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

internal sealed class GetBowlerAddressCountsQueryHandler(AppDbContext appDbContext, TimeProvider timeProvider)
    : IQueryHandler<GetBowlerAddressCountsQuery, BowlerAddressCountsDto>
{
    public async Task<BowlerAddressCountsDto> HandleAsync(
        GetBowlerAddressCountsQuery query, CancellationToken cancellationToken)
    {
        // One round trip. No row comes back when there is no living bowler.
        var counts = await appDbContext.Bowlers
            .AsNoTracking()
            .ClassifyAddresses(timeProvider.GetUtcNow())
            .Select(state => new
            {
                state.IsUnverified,
                state.HasNoAddress,
                state.IsMarkedCannotBeVerified,
                state.IsNotSent,
                state.IsVerified
            })
            .GroupBy(_ => 1)
            .Select(group => new BowlerAddressCountsDto
            {
                Unverified = group.Count(state => state.IsUnverified),
                NoAddress = group.Count(state => state.HasNoAddress),
                CannotBeVerified = group.Count(state => state.IsMarkedCannotBeVerified),
                NotSent = group.Count(state => state.IsNotSent),
                Verified = group.Count(state => state.IsVerified),
                All = group.Count()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return counts ?? new BowlerAddressCountsDto
        {
            Unverified = 0,
            NoAddress = 0,
            CannotBeVerified = 0,
            NotSent = 0,
            Verified = 0,
            All = 0
        };
    }
}
