using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class SideFundEarningRowFactory
{
    public const string ValidTournamentName = "Sample Open";
    public const string ValidFundName = "Youth Prize Fund";
    public const decimal ValidAmount = 100m;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);

    public static SideFundEarningRow Create(
        TournamentId? tournamentId = null,
        string? tournamentName = null,
        DateOnly? endDate = null,
        string? fundName = null,
        decimal? amount = null,
        bool isScholarship = false)
        => new(
            tournamentId ?? TournamentId.New(),
            tournamentName ?? ValidTournamentName,
            endDate ?? ValidEndDate,
            fundName ?? ValidFundName,
            amount ?? ValidAmount,
            isScholarship);
}
