using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxProfileCounts;

internal sealed class GetTaxProfileCountsQueryHandler(AppDbContext db)
    : IQueryHandler<GetTaxProfileCountsQuery, int>
{
    public Task<int> HandleAsync(GetTaxProfileCountsQuery query, CancellationToken cancellationToken)
        => db.Set<BowlerTaxDifference>()
            .Select(difference => difference.BowlerId)
            .Distinct()
            .CountAsync(cancellationToken);
}
