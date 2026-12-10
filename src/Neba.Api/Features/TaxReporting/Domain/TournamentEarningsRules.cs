using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

internal static class TournamentEarningsRules
{
    /// <summary>Only a Completed or Truncated tournament pays earnings. The reader's SQL copies this.</summary>
    public static bool Counts(TournamentStatus status)
        => status == TournamentStatus.Completed || status == TournamentStatus.Truncated;
}
