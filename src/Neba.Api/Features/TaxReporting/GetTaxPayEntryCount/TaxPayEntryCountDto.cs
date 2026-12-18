namespace Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

internal sealed record TaxPayEntryCountDto
{
    public required int Year { get; init; }

    public required int TotalEntries { get; init; }

    public required bool IsFinal { get; init; }

    public required IReadOnlyList<TaxPayTournamentEntryDto> Tournaments { get; init; }
}
