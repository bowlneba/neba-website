using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesQueryHandler(AppDbContext appDbContext, TimeProvider timeProvider)
    : IQueryHandler<ListBowlerAddressesQuery, PagedResult<BowlerAddressListItemDto>>
{
    public async Task<PagedResult<BowlerAddressListItemDto>> HandleAsync(
        ListBowlerAddressesQuery query, CancellationToken cancellationToken)
    {
        var bowlers = appDbContext.Bowlers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            bowlers = bowlers.WhereNameContains(query.Search, includeLastFirst: true);
        }

        var matching = bowlers
            .ClassifyAddresses(timeProvider.GetUtcNow())
            .Matching(query.Filter);

        var totalItems = await matching.CountAsync(cancellationToken);

        var rows = await matching
            .OrderBy(state => state.Bowler.Name.LastName)
            .ThenBy(state => state.Bowler.Name.FirstName)
            // Unique tie-break, so equal names never move between pages.
            .ThenBy(state => state.Bowler.Id)
            .ApplyPagination(query)
            .Select(state => new
            {
                state.Bowler.Id,
                state.Bowler.Name,
                state.Bowler.UsbcId,
                City = state.Bowler.Address != null ? state.Bowler.Address.City : null,
                Region = state.Bowler.Address != null ? state.Bowler.Address.Region : null,
                state.Bowler.SoftwareAddressStatus,
                state.Bowler.SoftwareAddressStatusAt,
                state.IsNotSent
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<BowlerAddressListItemDto>(
            [.. rows.Select(row => new BowlerAddressListItemDto
            {
                Id = row.Id,
                Name = row.Name,
                UsbcId = row.UsbcId,
                City = row.City,
                Region = row.Region,
                SoftwareSendStatus = row.SoftwareAddressStatus?.Name,
                SoftwareSendStatusAt = row.SoftwareAddressStatusAt,
                IsNotSent = row.IsNotSent
            })],
            totalItems);
    }
}
