using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class SidePrizeEarningDtoFactory
{
    public const string ValidTournamentName = "Sample Open";
    public const string ValidKind = "HighSideCut";
    public const decimal ValidAmount = 50m;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);

    public static SidePrizeEarningDto Create(
        TournamentId? tournamentId = null,
        string? tournamentName = null,
        DateOnly? endDate = null,
        string? kind = null,
        decimal? amount = null,
        bool? isScholarship = null)
        => new()
        {
            TournamentId = tournamentId ?? TournamentId.New(),
            TournamentName = tournamentName ?? ValidTournamentName,
            EndDate = endDate ?? ValidEndDate,
            Kind = kind ?? ValidKind,
            Amount = amount ?? ValidAmount,
            IsScholarship = isScholarship ?? false
        };
}
