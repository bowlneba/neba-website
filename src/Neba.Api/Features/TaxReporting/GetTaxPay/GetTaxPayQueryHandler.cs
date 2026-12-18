using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxPay;

internal sealed class GetTaxPayQueryHandler(
    TaxPayReader reader, TaxPayEntryCountReader counts, YearlyEarningsReader earnings)
    : IQueryHandler<GetTaxPayQuery, TaxPayDto>
{
    public async Task<TaxPayDto> HandleAsync(GetTaxPayQuery query, CancellationToken cancellationToken)
    {
        // One at a time: the readers share a database context.
        var threshold = await earnings.ReadThresholdAsync(query.Year, cancellationToken);
        var completion = await reader.ReadYearAsync(query.Year, cancellationToken);
        var rows = await reader.ListAsync(query.Year, cancellationToken);

        // The count is read only when there is an amount to mark.
        var total = rows.Count == 0
            ? 0
            : TaxPayCountRules.Total(await counts.ReadAsync(query.Year, cancellationToken));

        var amounts = rows
            .Select(row => new TaxPayAmountDto
            {
                BowlerId = row.BowlerId,
                BowlerName = row.Name.ToListName(),
                Amount = row.Amount,
                EntryCountWhenSet = row.EntryCountWhenSet,
                IsCountChanged = TaxPayCountRules.IsMarked(row.EntryCountWhenSet, total),
                EnteredByName = row.EnteredByName,
                EnteredAtUtc = row.EnteredAtUtc,
                Version = row.Version,
                CanBeChosen = !row.IsDeceased,
                ReturnStatus = row.NecStatus?.Name,
                NeedsCorrection = row.NeedsCorrection,
            })
            .OrderBy(amount => amount.BowlerName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new TaxPayDto
        {
            Year = query.Year,
            Threshold = threshold?.Amount,
            Completion = completion is null ? null : new TaxPayCompletionDto(completion.CompletedByName, completion.CompletedAtUtc),
            HasMarkedAmounts = amounts.Any(amount => amount.IsCountChanged),
            Amounts = amounts,
        };
    }
}