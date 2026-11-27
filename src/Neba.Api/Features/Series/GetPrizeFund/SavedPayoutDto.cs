using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Series.GetPrizeFund;

internal sealed record SavedPayoutDto(BowlerId BowlerId, string BowlerName, decimal Amount);
