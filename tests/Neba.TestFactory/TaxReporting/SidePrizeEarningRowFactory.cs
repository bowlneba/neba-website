using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class SidePrizeEarningRowFactory
{
    public const string ValidTournamentName = "Sample Open";
    public const decimal ValidAmount = 50m;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);

    public static SidePrizeEarningRow Create(
        TournamentId? tournamentId = null,
        string? tournamentName = null,
        DateOnly? endDate = null,
        SidePrizeKind? kind = null,
        decimal? amount = null,
        bool isScholarship = false)
        => new(
            tournamentId ?? TournamentId.New(),
            tournamentName ?? ValidTournamentName,
            endDate ?? ValidEndDate,
            kind ?? SidePrizeKind.HighSideCut,
            amount ?? ValidAmount,
            isScholarship);
}
