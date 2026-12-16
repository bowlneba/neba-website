using FastEndpoints;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxReturnCounts;

internal sealed class GetTaxReturnCountsQueryHandler(AppDbContext db)
    : IQueryHandler<GetTaxReturnCountsQuery, TaxReturnCountsDto>
{
    public async Task<TaxReturnCountsDto> HandleAsync(GetTaxReturnCountsQuery query, CancellationToken cancellationToken)
    {
        var counts = await db.CountNeedingAttentionAsync(new TaxFilingKey(query.Form, query.TaxYear), cancellationToken);

        return new TaxReturnCountsDto(counts.Rejected, counts.Error, counts.Changed);
    }
}
