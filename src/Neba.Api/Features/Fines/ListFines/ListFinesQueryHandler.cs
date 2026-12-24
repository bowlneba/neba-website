using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListFines;

internal sealed class ListFinesQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListFinesQuery, PagedResult<BowlerFineDto>>
{
    public async Task<PagedResult<BowlerFineDto>> HandleAsync(ListFinesQuery query, CancellationToken cancellationToken)
    {
        // A fine shows in the year it was given and the year it was paid. Unpaid ones always show.
        var fines = appDbContext.BowlerFines
            .AsNoTracking()
            .Where(fine => fine.Status == FineStatus.Unpaid
                || fine.GivenTournament.StartDate.Year == query.Year
                || (fine.PaidOn != null && fine.PaidOn.Value.Year == query.Year));

        if (query.Status is { } status)
        {
            fines = fines.Where(fine => fine.Status == status);
        }

        var totalItems = await fines.CountAsync(cancellationToken);
        var items = await fines.InListOrder().ApplyPagination(query).SelectDto().ToListAsync(cancellationToken);

        return new PagedResult<BowlerFineDto>(items, totalItems);
    }
}
