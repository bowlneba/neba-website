using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

internal sealed record TaxPayTournamentEntryDto(
    TournamentId TournamentId, string Name, DateOnly EndDate, string Type, int? Entries, string Source, string? Gap);
