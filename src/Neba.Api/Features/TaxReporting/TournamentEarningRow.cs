using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A tournament prize a bowler earned in a tax year.</summary>
internal sealed record TournamentEarningRow(TournamentId TournamentId, string TournamentName, DateOnly EndDate, int Place, decimal Amount, bool IsScholarship);