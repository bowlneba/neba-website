using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

internal sealed class GetTaxPayEntryCountQueryHandler(TaxPayEntryCountReader reader)
    : IQueryHandler<GetTaxPayEntryCountQuery, TaxPayEntryCountDto>
{
    public async Task<TaxPayEntryCountDto> HandleAsync(GetTaxPayEntryCountQuery query, CancellationToken cancellationToken)
    {
        var facts = await reader.ReadAsync(query.Year, cancellationToken);

        return new TaxPayEntryCountDto
        {
            Year = query.Year,
            TotalEntries = TaxPayCountRules.Total(facts),
            IsFinal = TaxPayCountRules.IsFinal(facts),
            Tournaments = [.. facts.OrderBy(f => f.EndDate).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .Select(f => new TaxPayTournamentEntryDto(
                    f.Id, f.Name, f.EndDate, f.Type.Name, f.Entries, f.Source.Name, TaxPayCountRules.Gap(f)?.Name))],
        };
    }
}