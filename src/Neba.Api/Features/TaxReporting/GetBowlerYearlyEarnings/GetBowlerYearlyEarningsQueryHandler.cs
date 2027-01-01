using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

internal sealed class GetBowlerYearlyEarningsQueryHandler(YearlyEarningsReader reader)
    : IQueryHandler<GetBowlerYearlyEarningsQuery, ErrorOr<BowlerYearlyEarningsDto>>
{
    public async Task<ErrorOr<BowlerYearlyEarningsDto>> HandleAsync(
        GetBowlerYearlyEarningsQuery query, CancellationToken cancellationToken)
    {
        var earnings = await reader.ReadBowlerAsync(query.Year, query.BowlerId, cancellationToken);

        return earnings is null
            ? TaxReportingErrors.BowlerNotFound(query.BowlerId)
            : new BowlerYearlyEarningsDto
            {
                BowlerId = earnings.BowlerId,
                Name = earnings.Name,
                Year = query.Year,
                CanTakeScholarship = earnings.CanTakeScholarship,
                Tournaments = [.. earnings.Tournaments.Select(tournament => new TournamentEarningDto
                {
                    TournamentId = tournament.TournamentId,
                    TournamentName = tournament.TournamentName,
                    EndDate = tournament.EndDate,
                    Place = tournament.Place,
                    Amount = tournament.Amount,
                    IsScholarship = tournament.IsScholarship
                })],
                SeriesPayouts = [.. earnings.SeriesPayouts.Select(payout => new SeriesPayoutEarningDto
                {
                    SeriesId = payout.SeriesId,
                    SeriesName = payout.SeriesName,
                    PayoutDate = payout.PayoutDate,
                    Position = payout.Position,
                    Amount = payout.Amount
                })],
                SidePrizes = [.. earnings.SidePrizes.Select(prize => new SidePrizeEarningDto
                {
                    TournamentId = prize.TournamentId,
                    TournamentName = prize.TournamentName,
                    EndDate = prize.EndDate,
                    Kind = prize.Kind.Name,
                    Amount = prize.Amount,
                    IsScholarship = prize.IsScholarship
                })],
                SideFundEarnings = [.. earnings.SideFunds.Select(win => new SideFundEarningDto
                {
                    TournamentId = win.TournamentId,
                    TournamentName = win.TournamentName,
                    EndDate = win.EndDate,
                    FundName = win.FundName,
                    Amount = win.Amount,
                    IsScholarship = win.IsScholarship
                })]
            };
    }
}