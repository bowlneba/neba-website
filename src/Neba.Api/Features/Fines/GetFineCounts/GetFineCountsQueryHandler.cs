using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.GetFineCounts;

internal sealed class GetFineCountsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<GetFineCountsQuery, FineCountsDto>
{
    public async Task<FineCountsDto> HandleAsync(GetFineCountsQuery query, CancellationToken cancellationToken)
        => new()
        {
            Unpaid = await appDbContext.BowlerFines.CountAsync(fine => fine.Status == FineStatus.Unpaid, cancellationToken)
        };
}
