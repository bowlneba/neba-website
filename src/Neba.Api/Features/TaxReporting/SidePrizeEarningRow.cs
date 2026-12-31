using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A side prize that counts as earnings. Read-only here; it is edited on the tournament's prize list.</summary>
internal sealed record SidePrizeEarningRow(
    TournamentId TournamentId, string TournamentName, DateOnly EndDate, SidePrizeKind Kind, decimal Amount, bool IsScholarship);
