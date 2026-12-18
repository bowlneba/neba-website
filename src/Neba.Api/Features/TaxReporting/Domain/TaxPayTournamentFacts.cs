using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>One tournament's part of a year's entry count. Entries is null only for a Baker with no stored count.</summary>
internal sealed record TaxPayTournamentFacts(
    TournamentId Id,
    string Name,
    DateOnly EndDate,
    TournamentType Type,
    TournamentStatus Status,
    bool ResultsRecorded,
    int? Entries,
    TaxPayEntrySource Source);
