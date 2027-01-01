using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A side prize fund win. Read-only here; it is edited on the tournament's side prize funds page.</summary>
internal sealed record SideFundEarningRow(
    TournamentId TournamentId, string TournamentName, DateOnly EndDate, string FundName, decimal Amount, bool IsScholarship);
