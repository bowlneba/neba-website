using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

public static class SidePrizeEarningResponseFactory
{
    public const string ValidTournamentName = "Sample Open";
    public const string ValidKind = "HighSideCut";
    public const decimal ValidAmount = 50m;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);

    public static SidePrizeEarningResponse Create(
        TournamentId? tournamentId = null,
        string? tournamentName = null,
        DateOnly? endDate = null,
        string? kind = null,
        decimal? amount = null,
        bool? isScholarship = null)
        => new()
        {
            TournamentId = (tournamentId ?? TournamentId.New()).Value.ToString(),
            TournamentName = tournamentName ?? ValidTournamentName,
            EndDate = endDate ?? ValidEndDate,
            Kind = kind ?? ValidKind,
            Amount = amount ?? ValidAmount,
            IsScholarship = isScholarship ?? false
        };
}
