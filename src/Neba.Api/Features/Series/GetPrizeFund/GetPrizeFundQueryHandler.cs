using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.GetPrizeFund;

internal sealed class GetPrizeFundQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<GetPrizeFundQuery, ErrorOr<PrizeFundDto>>
{
    public async Task<ErrorOr<PrizeFundDto>> HandleAsync(GetPrizeFundQuery query, CancellationToken cancellationToken)
    {
        var series = appDbContext.Series.AsNoTracking().Where(s => s.Id == query.SeriesId);

        // Version first: a write that lands after this makes the next save a 409.
        var header = await series
            .Select(s => new
            {
                s.Version,
                FinalistCount = s.Finale == null ? null : (int?)s.Finale.FinalistCount,
                PositionCount = s.Positions.Count,
                LastSurvivorCount = s.Stages.Where(stage => stage.Kind == StageKind.Survivor)
                    .OrderByDescending(stage => stage.Order)
                    .Select(stage => stage.AdvancingCount)
                    .FirstOrDefault(),
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (header is null)
        {
            return SeriesErrors.NotFound(query.SeriesId);
        }

        var amounts = await series.SelectMany(s => s.PrizeFund)
            .Select(a => new { a.Position, a.Amount })
            .ToDictionaryAsync(a => a.Position, a => a.Amount, cancellationToken);

        var payouts = await series.SelectMany(s => s.Payouts)
            .Select(p => new { p.Position, p.BowlerId, p.Bowler.Name, p.Amount })
            .ToDictionaryAsync(p => p.Position, cancellationToken);

        var rows = amounts.Keys.Union(payouts.Keys).Order()
            .Select(position => new PrizeFundRowDto(
                position,
                amounts.TryGetValue(position, out var amount) ? amount : (decimal?)null,
                payouts.TryGetValue(position, out var payout)
                    ? new SavedPayoutDto(payout.BowlerId, payout.Name.ToDisplayName(), payout.Amount)
                    : null))
            .ToList();

        return new PrizeFundDto(
            header.Version,
            SeriesPayoutRules.ExpectedPositionCount(header.PositionCount, header.LastSurvivorCount),
            header.FinalistCount,
            rows);
    }
}
