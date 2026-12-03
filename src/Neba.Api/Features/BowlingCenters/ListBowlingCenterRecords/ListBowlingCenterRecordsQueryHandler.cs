using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListBowlingCenterRecordsQuery, PagedResult<BowlingCenterRecordSummaryDto>>
{
    public async Task<PagedResult<BowlingCenterRecordSummaryDto>> HandleAsync(
        ListBowlingCenterRecordsQuery query, CancellationToken cancellationToken)
    {
        var centers = appDbContext.BowlingCenters
            .AsNoTracking()
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter]);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = LikePattern.Contains(query.Search);
            centers = centers.Where(center => EF.Functions.ILike(center.Name, pattern, LikePattern.EscapeCharacter));
        }

        var totalItems = await centers.CountAsync(cancellationToken);

        var items = await centers
            .OrderBy(center => center.Name)
            .ThenBy(center => center.CertificationNumber)
            .ApplyPagination(query)
            .Select(center => new BowlingCenterRecordSummaryDto
            {
                CertificationNumber = center.CertificationNumber.Value,
                Name = center.Name,
                City = center.Address.City,
                Region = center.Address.Region,
                Status = center.Status.Name
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<BowlingCenterRecordSummaryDto>(items, totalItems);
    }
}
