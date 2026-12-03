using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.SearchBowlers;

internal sealed class SearchBowlersQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<SearchBowlersQuery, IReadOnlyCollection<BowlerSearchSummary>>
{
    internal const int MaxResults = 20;

    public async Task<IReadOnlyCollection<BowlerSearchSummary>> HandleAsync(
        SearchBowlersQuery query, CancellationToken cancellationToken)
        => await appDbContext.Bowlers
            .AsNoTracking()
            // Deceased bowlers cannot be picked (docs/learnings/backend.md, "Deceased bowlers").
            .Where(bowler => !bowler.IsDeceased)
            .WhereNameContains(query.Name, includeLastFirst: false)
            .OrderBy(bowler => bowler.Name.LastName)
            .ThenBy(bowler => bowler.Name.FirstName)
            .Take(MaxResults)
            .Select(bowler => new BowlerSearchSummary
            {
                Id = bowler.Id,
                Name = bowler.Name,
                UsbcId = bowler.UsbcId
            })
            .ToListAsync(cancellationToken);
}
