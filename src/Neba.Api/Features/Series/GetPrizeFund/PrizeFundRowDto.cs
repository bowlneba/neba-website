namespace Neba.Api.Features.Series.GetPrizeFund;

internal sealed record PrizeFundRowDto(int Position, decimal? Amount, SavedPayoutDto? Payout);
