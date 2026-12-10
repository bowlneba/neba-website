using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A Series payout a bowler earned in a tax year, dated by its Series Payout Date.</summary>
internal sealed record SeriesPayoutEarningRow(SeriesId SeriesId, string SeriesName, DateOnly PayoutDate, int Position, decimal Amount);
