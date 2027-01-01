using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class SideFundEarningDtoFactory
{
    public const string ValidTournamentName = "Sample Open";
    public const string ValidFundName = "Youth Prize Fund";
    public const decimal ValidAmount = 100m;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);

    public static SideFundEarningDto Create(
        TournamentId? tournamentId = null,
        string? tournamentName = null,
        DateOnly? endDate = null,
        string? fundName = null,
        decimal? amount = null,
        bool isScholarship = false)
        => new()
        {
            TournamentId = tournamentId ?? TournamentId.New(),
            TournamentName = tournamentName ?? ValidTournamentName,
            EndDate = endDate ?? ValidEndDate,
            FundName = fundName ?? ValidFundName,
            Amount = amount ?? ValidAmount,
            IsScholarship = isScholarship
        };
}
