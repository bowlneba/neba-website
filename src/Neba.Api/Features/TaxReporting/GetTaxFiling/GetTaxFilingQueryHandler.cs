using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxFiling;

internal sealed class GetTaxFilingQueryHandler(AppDbContext db)
    : IQueryHandler<GetTaxFilingQuery, ErrorOr<TaxFilingDto>>
{
    public async Task<ErrorOr<TaxFilingDto>> HandleAsync(GetTaxFilingQuery query, CancellationToken cancellationToken)
    {
        var filing = await db.TaxFilings.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == query.Id, cancellationToken);

        if (filing is null)
        {
            return TaxFilingErrors.NotFound(query.Id);
        }

        var rows = await db.ListByFilingAsync(filing.Id, cancellationToken);

        // A Prepare also discards old Error rows; they are not its results.
        if (filing.Kind == TaxFilingKind.Prepare)
        {
            rows = [.. rows.Where(row => row.PreparedFilingId == filing.Id)];
        }

        var ids = rows.ConvertAll(row => row.BowlerId);
        var names = await db.Bowlers.AsNoTracking()
            .Where(bowler => ids.Contains(bowler.Id))
            .Select(bowler => new { bowler.Id, bowler.Name })
            .ToDictionaryAsync(bowler => bowler.Id, bowler => bowler.Name, cancellationToken);

        return new TaxFilingDto(
            filing.Id,
            filing.Kind.Name,
            filing.State.Name,
            filing.FailureCode?.Name,
            filing.ReturnCount,
            [.. rows
                .Select(row => new TaxFilingResultDto(
                    row.Id, row.BowlerId, names[row.BowlerId].ToListName(), row.Status.Name, row.ErrorCode, row.ErrorField))
                .OrderBy(row => row.BowlerName, StringComparer.OrdinalIgnoreCase)]);
    }
}
